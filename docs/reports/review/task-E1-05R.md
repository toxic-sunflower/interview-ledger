# E1-05R Review of stage E1 (whole stage)

IDs: BR-01..10, NFR-01, NFR-04.
Reviewed: `LedgerEngine.cs`, `Persistence/LedgerSql.cs`, `LedgerStore.cs`, `LedgerMigrator.cs`, `Migrations.cs`, `Domain/*`, spec `docs/specs/ledger_engine.md`, reports E1-01..E1-04.

## Verification
- `./verify.sh`: exit 0. Build 0 warnings, 0 errors. Tests: 87 total, 87 passed, 0 failed. TRX: `/home/serafim/projects/interviews/ledger/TestResults/backend.trx`.

## Checks
- Concurrency (BR-09): only database transactions (READ COMMITTED), no locks, retries or other mechanisms. Order in all three operations is `Ledgers` check → `LedgerTransactions` → `LedgerState` → `LedgerJournal` (`LedgerEngine.cs:80-211`). Lock order is uniform, so no deadlocks.
  - Same reference in parallel: the second `INSERT ... ON CONFLICT DO NOTHING` waits for the first transaction; after its commit the following `SELECT` sees the row (new statement snapshot). After its rollback the second proceeds as a new create.
  - Commit/Unwind in parallel: the guarded `UPDATE ... WHERE status = 'Suspense'` re-evaluates after the wait and returns no row for the loser (INV-5).
  - Parallel suspenses: serialized on the single `LedgerState` row; `booked - reserved >= @amount` is checked and applied in one statement.
- Transactions (BR-10, NFR-01): one transaction per operation. Explicit rollback on every non-success outcome. Results and logs come after `CommitAsync`/`RollbackAsync`. On exception the transaction is disposed and rolled back. Journal uses balances from `UPDATE ... RETURNING`.
- SQL in constants: all DML is in `LedgerSql.cs`; `LedgerEngine.cs` has no SQL. DDL is in `Migrations.cs` inside `Execute.Sql` (schema text, not query methods).
- Persistence isolation: Dapper and `NpgsqlTransaction` calls only in `LedgerStore` (internal). Engine calls the store only.
- Spec compliance: sections 4, 5, 6.2-6.6, 8, 9, 10.1-10.4 match. Guard clauses throw before database work. Log template, outcome names and levels are exact. Seed gives ledger 1, EUR, booked 100000, reserved 0; `Migrate` is repeatable (FluentMigrator version table). `ListTransactions` is ordered by `id`.

## Findings
- F1 (low) `Migrations.cs:51-59`: INV-7 (journal append-only) and INV-8 (one `Suspense` row, at most one `Commit`/`Unwind` per transaction) are enforced by engine flow only; the DB has no trigger or unique index for them. Spec 2 says "as far as possible"; a partial unique index on `(transaction_id)` for `operation = 'Suspense'` would cover INV-8. No action required for acceptance.
- F2 (low) `LedgerEngine.cs:110-116`: an existing ledger without a `LedgerState` row yields `InsufficientFunds` in Suspense (guarded `UPDATE` returns no row) and an `InvalidOperationException` in Commit/Unwind. Seed and tests always create both rows. No action.
- F3 (low) `LedgerEngine.cs:60-78`: `ListTransactions` is two statements under READ COMMITTED; consistent because ledgers and transactions are never deleted. No action.
- F4 (info) `LedgerEngine.cs:25-45`: guard clauses throw synchronously, not through the returned task (spec 8: "thrown before any database work"; satisfied).
- F5 (info) `git status` is not clean: changes of E1-01 fixes, V-01 (`verify.sh`), and reports E1-02R..E1-04R are uncommitted. The Supervisor must commit them in task order.

No blocker, no major finding.

## Verdict
ACCEPT
