# Ledger Engine Specification

Stage 1. Scope: domain, application and persistence of the ledger. HTTP, deployment and UI are out of scope.
Source: `docs/CBS_Ledger_Interview_Candidate_BRD_v1_7.docx`.

## 1. Traceability

| ID | Section |
|----|---------|
| BR-01 | 6.2 |
| BR-02 | 6.4 |
| BR-03 | 6.3 |
| BR-04 | 3, 6.5, 6.6 |
| BR-05 | 5, 8 |
| BR-06 | 4 (CHECK), 6.2 |
| BR-07 | 6.3, 6.4 |
| BR-08 | 6.2-6.4 |
| BR-09 | 7 |
| BR-10 | 7, 6.2 |
| NFR-01 | 7 |
| NFR-04 | 9 |

## 2. Rules

- Money is `long`, integer minor units (cents). No floats.
- Currency is EUR. One ledger.
- Persistence lives in `Ledger.Backend.Core`; all database access is isolated there.
- PostgreSQL, Dapper. SQL text is kept in constants inside persistence, never inline in methods.
- Every operation is a single database transaction. No other concurrency mechanism.
- Invariants are enforced in the database as far as possible, and duplicated in the domain.
- The engine returns business outcomes as C# native unions, not exceptions. Infrastructure failures (database unavailable, timeout) are exceptions.
- `reference` is the idempotency key.
- Table names are PascalCase, column names are snake_case.

## 3. Domain

- Balances: `Booked`, `Reserved`, `Available = Booked - Reserved` (never stored).
- Transaction statuses: `Suspense`, `Committed`, `Unwound`. `Suspense` moves to `Committed` or `Unwound`; both are final.
- Operations: `Suspense`, `Commit`, `Unwind`.

## 4. Data model

Every table has a surrogate primary key `id` and `created_at`, `updated_at` (`timestamptz`, not null). Exception: `LedgerJournal` has no `updated_at` (rows are never updated).

**Ledgers**: `id` (PK), `currency` (text, `'EUR'`).

**LedgerState**: `id` (PK), `ledger_id` (FK Ledgers, unique), `booked` (bigint), `reserved` (bigint).
- CHECK `booked >= 0`, `reserved >= 0`, `reserved <= booked`.

**LedgerTransactions**: `id` (PK), `ledger_id` (FK Ledgers), `reference` (text), `amount` (bigint), `status` (text).
- UNIQUE INDEX `(ledger_id, reference)`.
- CHECK `amount > 0`, `status IN ('Suspense','Committed','Unwound')`, `reference <> ''`.
- Holds the current state of each transaction.

**LedgerJournal**: `id` (PK, identity), `ledger_id` (FK Ledgers), `transaction_id` (FK LedgerTransactions), `operation` (text: `Suspense`/`Commit`/`Unwind`), `amount` (bigint), `booked_after` (bigint), `reserved_after` (bigint), `created_at`.
- Append-only: rows are never updated or deleted. The database rejects `UPDATE` and `DELETE` (trigger, SQLSTATE 23514).
- One row per successful state change. Replays and rejected operations write nothing. Partial unique indexes on `(transaction_id)` allow one `Suspense` row and at most one `Commit`/`Unwind` row per transaction.

## 5. Invariants

- INV-1: `booked >= 0`, `reserved >= 0`, `available >= 0` (DB CHECK).
- INV-2: `amount > 0` (DB CHECK).
- INV-3: `(ledger_id, reference)` is unique (DB unique index).
- INV-4: `available` is derived, not stored.
- INV-5: a final status never changes (guarded `UPDATE ... WHERE status = 'Suspense'`).
- INV-6: `reserved` = sum of `amount` of transactions in `Suspense`.
- INV-7: journal rows are never modified.
- INV-8: each transaction has exactly one `Suspense` journal row and at most one of `Commit`/`Unwind`.

## 6. Operations

All operations run inside one database transaction. On any non-success outcome the transaction is rolled back and state is unchanged. `ledgerId` is a parameter of every engine method; the engine never chooses it. The ledger and its initial state are created by a seed migration (section 10.3), not by the engine.

Common order for 6.2-6.4 (the only order, no other is allowed):
1. Check arguments (section 8). Invalid arguments throw, no database work.
2. Open a database transaction.
3. `SELECT id FROM Ledgers WHERE id = @ledger_id`. No row: `LedgerNotFound`.
4. Work with `LedgerTransactions` (it takes the key or the row lock).
5. Then change `LedgerState` with a guarded `UPDATE ... RETURNING` (check, change and read balances in one statement).
6. Then write `LedgerJournal` using the balances returned by step 5.
7. Commit.

`LedgerState` is the serialization point: every state change goes through its single row, so competing operations execute one after another (BR-09).

### 6.2 Suspense(ledgerId, reference, amount)
1. Common steps 1-3.
2. `INSERT INTO LedgerTransactions (ledger_id, reference, amount, status, created_at, updated_at) VALUES (@ledger_id, @reference, @amount, 'Suspense', now(), now()) ON CONFLICT (ledger_id, reference) DO NOTHING RETURNING id`.
3. No row returned (reference exists): read `reference`, `amount`, `status` of the existing row. Same amount: roll back, `Replayed(transaction)` in its current status (even if final). Different amount: roll back, `Conflict(ReferenceReuse)`.
4. Row returned: `UPDATE LedgerState SET reserved = reserved + @amount, updated_at = now() WHERE ledger_id = @ledger_id AND booked - reserved >= @amount RETURNING booked, reserved`. This reduces `available` by `amount`; `booked` is unchanged.
5. No row returned (insufficient funds): roll back (the insert from step 2 disappears), `Conflict(InsufficientFunds)`. If the `LedgerState` row of the ledger does not exist, this is a data error: throw `InvalidOperationException` (rolled back), the same as in Commit and Unwind.
6. `INSERT INTO LedgerJournal` with `transaction_id` from step 2, operation `Suspense`, `amount`, `booked_after`, `reserved_after` from step 4.
7. Commit. Result `Created(transaction)`.

### 6.3 Commit(ledgerId, reference)
1. Common steps 1-3.
2. `UPDATE LedgerTransactions SET status = 'Committed', updated_at = now() WHERE ledger_id = @ledger_id AND reference = @reference AND status = 'Suspense' RETURNING id, amount`.
3. No row returned: read the transaction. Missing: `NotFound`. Status `Committed`: `Replayed(transaction)`. Status `Unwound`: `Conflict(FinalState)`. Roll back in all three cases.
4. Row returned: `UPDATE LedgerState SET booked = booked - @amount, reserved = reserved - @amount, updated_at = now() WHERE ledger_id = @ledger_id RETURNING booked, reserved`. `available` is unchanged.
5. `INSERT INTO LedgerJournal` with `transaction_id` from step 2, operation `Commit`, `amount`, `booked_after`, `reserved_after`.
6. Commit. Result `Done(transaction)`.

### 6.4 Unwind(ledgerId, reference)
1. Common steps 1-3.
2. `UPDATE LedgerTransactions SET status = 'Unwound', updated_at = now() WHERE ledger_id = @ledger_id AND reference = @reference AND status = 'Suspense' RETURNING id, amount`.
3. No row returned: read the transaction. Missing: `NotFound`. Status `Unwound`: `Replayed(transaction)`. Status `Committed`: `Conflict(FinalState)`. Roll back in all three cases.
4. Row returned: `UPDATE LedgerState SET reserved = reserved - @amount, updated_at = now() WHERE ledger_id = @ledger_id RETURNING booked, reserved`. `available` increases by `amount`; `booked` is unchanged.
5. `INSERT INTO LedgerJournal` with `transaction_id` from step 2, operation `Unwind`, `amount`, `booked_after`, `reserved_after`.
6. Commit. Result `Done(transaction)`.

### 6.5 GetLedger(ledgerId)
Reads `Ledgers` and `LedgerState`. Ledger missing: `LedgerNotFound`. Otherwise `LedgerSnapshot` (currency, booked, reserved, available).

### 6.6 ListTransactions(ledgerId)
Ledger missing: `LedgerNotFound`. Otherwise all transactions of the ledger with `reference`, `amount`, `status`. The ledger check and the list are read in one `REPEATABLE READ` transaction.

## 7. Concurrency and durability

- Concurrency is resolved by database transactions only. Every state change goes through the single `LedgerState` row with a guarded `UPDATE ... RETURNING`; competing operations execute one after another and each successful operation takes effect exactly once (BR-09).
- Lock order is always `LedgerTransactions` row first, then `LedgerState`. This rules out deadlocks.
- Concurrent creates with the same reference: the second `INSERT` waits for the first transaction. If the first commits, the second gets no row and follows the replay/conflict rules of 6.2. If the first rolls back (insufficient funds), the second proceeds as a new create.
- Competing commit/unwind on one suspense: the first changes the status; the next ones get no row from the guarded `UPDATE`, read the final status and receive replay or `Conflict(FinalState)`.
- The CHECK constraints (section 4) remain as the last line of defense.
- A result is returned only after the transaction commits (BR-10, NFR-01).

## 8. Argument checks

Invalid arguments are programming errors, not business outcomes: the engine throws, it does not return a union case. Field validation of client input (formats, limits such as maximum reference length and maximum amount) is done by the API layer before calling the engine.

Engine guard clauses, thrown before any database work:
- `reference` is `null`: `ArgumentNullException`.
- `reference` is empty or whitespace: `ArgumentException`.
- `amountMinor <= 0`: `ArgumentOutOfRangeException`.
- `ledgerId <= 0`: `ArgumentOutOfRangeException`.

## 9. Results

Native C# unions. Supporting types:
- `Transaction`: `Reference` (string), `AmountMinor` (long), `Status` (`Suspense` | `Committed` | `Unwound`).
- `LedgerSnapshot`: `Currency` (string), `BookedMinor`, `ReservedMinor`, `AvailableMinor` (long).
- `Conflict`: `Reason` (`ReferenceReuse` | `InsufficientFunds` | `FinalState`).

Unions per operation:

| Operation | Union cases |
|-----------|-------------|
| Suspense | `Created(Transaction)`, `Replayed(Transaction)`, `LedgerNotFound`, `Conflict` (`ReferenceReuse`, `InsufficientFunds`) |
| Commit, Unwind | `Done(Transaction)`, `Replayed(Transaction)`, `LedgerNotFound`, `NotFound`, `Conflict` (`FinalState`) |
| GetLedger | `LedgerSnapshot`, `LedgerNotFound` |
| ListTransactions | `TransactionList(IReadOnlyList<Transaction>)`, `LedgerNotFound` |

`NotFound` means the transaction reference is unknown; `LedgerNotFound` means the ledger id is unknown.

Logging (NFR-04): the engine logs its own part through `ILogger`, one entry per operation outcome (success and rejection) with operation, ledger id, reference, amount and outcome. Other layers log their own parts.

## 10. Public contract

Tests and callers depend only on this section. Implementation details are free.

### 10.1 Engine
Namespace `Ledger.Backend.Core`.

```csharp
public interface ILedgerEngine
{
    Task<SuspenseResult>   SuspenseAsync(long ledgerId, string reference, long amountMinor, CancellationToken ct = default);
    Task<CommitResult>     CommitAsync(long ledgerId, string reference, CancellationToken ct = default);
    Task<UnwindResult>     UnwindAsync(long ledgerId, string reference, CancellationToken ct = default);
    Task<LedgerQueryResult> GetLedgerAsync(long ledgerId, CancellationToken ct = default);
    Task<TransactionsQueryResult> ListTransactionsAsync(long ledgerId, CancellationToken ct = default);
}

public sealed class LedgerEngine : ILedgerEngine
{
    public LedgerEngine(NpgsqlDataSource dataSource, ILogger<LedgerEngine> logger);
}
```

`Ledgers.id` is `bigint` (`long`).

### 10.2 Types
Namespace `Ledger.Backend.Domain`. All are `sealed record` unless stated.

- `enum TransactionStatus { Suspense, Committed, Unwound }`
- `enum ConflictReason { ReferenceReuse, InsufficientFunds, FinalState }`
- `Transaction(string Reference, long AmountMinor, TransactionStatus Status)`
- Case types: `Created(Transaction Transaction)`, `Replayed(Transaction Transaction)`, `Done(Transaction Transaction)`, `LedgerNotFound()`, `NotFound()`, `Conflict(ConflictReason Reason)`, `LedgerSnapshot(string Currency, long BookedMinor, long ReservedMinor, long AvailableMinor)`, `TransactionList(IReadOnlyList<Transaction> Items)`.
- Native C# unions, consumed with `switch` over case types:
  - `SuspenseResult(Created, Replayed, LedgerNotFound, Conflict)`
  - `CommitResult(Done, Replayed, LedgerNotFound, NotFound, Conflict)`
  - `UnwindResult(Done, Replayed, LedgerNotFound, NotFound, Conflict)`
  - `LedgerQueryResult(LedgerSnapshot, LedgerNotFound)`
  - `TransactionsQueryResult(TransactionList, LedgerNotFound)`
- `TransactionList.Items` is ordered by `LedgerTransactions.id` ascending.

### 10.3 Database preparation
Namespace `Ledger.Backend.Core.Persistence`.

```csharp
public static class LedgerMigrator
{
    public static void Migrate(string connectionString);
}
```

`Migrate` applies all FluentMigrator migrations and is safe to call repeatedly. The migrations create the schema, and one seed migration inserts the ledger: `Ledgers` row with explicit `id = 1` (the identity sequence is moved past it), `currency = 'EUR'`, and `LedgerState` row with `ledger_id = 1`, `booked = 100000`, `reserved = 0`. Migrations run once per database, so a restart does not reset the balances. Tests that need their own ledger insert additional rows directly with SQL (tables and columns from section 4): one `Ledgers` row (`currency = 'EUR'`, a new id) and one `LedgerState` row with the `booked` and `reserved` the test needs. Tests must not rely on the seeded ledger `id = 1` being unchanged.

### 10.4 Logging (NFR-04)
One entry per outcome, message template exactly:
`Ledger operation {Operation} ledger={LedgerId} reference={Reference} amount={AmountMinor} outcome={Outcome}`
- `Operation`: `Suspense`, `Commit`, `Unwind`, `GetLedger`, `ListTransactions`.
- `Outcome`: the case type name (for `Conflict`: `Conflict:<Reason>`).
- Level: `Information` for success (`Created`, `Replayed`, `Done`, `LedgerSnapshot`, `TransactionList`), `Warning` for all rejections.
- `Reference` and `AmountMinor` are absent from queries and from entries where the value is not available.
- Tests read entries through an in-memory `ILoggerProvider`, using the structured state keys `Operation`, `LedgerId`, `Reference`, `AmountMinor`, `Outcome`.

### 10.5 Projects
- Test project: `code/backend/test/Ledger.Backend.Tests/Ledger.Backend.Tests.csproj`, added by the Tester to `code/backend/Ledger.Backend.slnx` in folder `/test/`.
- `./verify.sh` belongs to the deploy stage and is not a Tester dependency. The Tester runs `dotnet test code/backend/Ledger.Backend.slnx`.
