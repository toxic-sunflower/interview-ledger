# E1-01R Reviewer: review of E1-01

Task ID: E1-01R. Covers: BR-01..10, NFR-01 (as claimed by E1-01).
Reviewed: `docs/tasks/01-ledger-engine.md` (E1-01), `docs/reports/backend/task-E1-01.md`, `code/backend/test/Ledger.Backend.Tests/**`, `Ledger.Backend.slnx`. Read-only; `source/**` was not used to judge the tests.

## Command run + exit code
- `./verify.sh`: exit 1. Restore and build succeed. Tests: 81 total, 19 passed, 62 failed.
- 61 failures are `NotImplementedException` from `LedgerEngine`; 1 (`Cancelled_call_does_not_change_state`) expects `OperationCanceledException` and gets `NotImplementedException`.
- TRX: `TestResults/backend.trx`.
- Exit 1 is expected for a Tester task (red suite on unimplemented behavior, runtime failures only; build is green).
- Mismatch with the report: the report says 81/81 fail in `PostgresFixture.InitializeAsync` because `LedgerMigrator.Migrate` throws. In the current tree `Migrate` works (E1-03 code is present), so the fixture starts and the failures moved to the engine methods. The report numbers are stale, not wrong at the time of writing.
- The 19 passing tests: guard clauses (implemented in E1-02), DB constraint tests (INV-1..4, naming/audit columns), `Infrastructure_failure_is_an_exception_not_a_union_case` (see F1).

## Coverage vs spec
| Spec item | Tests | Status |
|---|---|---|
| 6.2 created, replay (all 3 statuses), reference reuse, insufficient funds, ledger not found, rollback of the insert | `SuspenseTests.cs` | covered, F2 gap |
| 6.3 / 6.4 done, replay, not found, final-state conflict, ledger not found, journal row | `CommitUnwindTests.cs` | covered |
| 6.5 / 6.6 snapshot, list order, scoping, ledger not found | `QueryAndGuardTests.cs:1-60` | covered |
| 8 guard clauses (null, empty/whitespace, amount <= 0, ledgerId <= 0, before any DB work) | `QueryAndGuardTests.cs:60-125` | covered |
| BR-01..03 balances | Suspense/Commit/Unwind tests assert full `LedgerSnapshot` | covered |
| INV-1..8 | `InvariantTests.cs` | covered |
| 7 concurrency: parallel creates with one reference, parallel commit/unwind on one suspense, many parallel suspenses, no deadlocks | `ConcurrencyTests.cs` | covered, F3 weak |
| rollback leaves state unchanged | `RollbackDurabilityLoggingTests.cs:17-60` | covered |
| durability across reconnect, result after commit | `RollbackDurabilityLoggingTests.cs:90-138` | covered |
| 10.4 logging (template, levels, state keys, query entries) | `RollbackDurabilityLoggingTests.cs:140-225` | covered, F5 gap |

No test is weakened, skipped or commented out. Assertions are specific (full records/snapshots compared with `Be`, exact counts, journal values). Tests use only the spec 10 contract plus SQL on spec 4 tables, and do not rely on seeded ledger 1.

## Findings

| # | Severity | Location | Finding |
|---|---|---|---|
| F1 | Medium | `RollbackDurabilityLoggingTests.cs:85` | `Infrastructure_failure_is_an_exception_not_a_union_case` asserts `ThrowAsync<Exception>()`. It passes today on the stub's `NotImplementedException`, and would pass for any exception. It does not prove that a database failure surfaces as an infrastructure exception. Should assert `NpgsqlException` (or `SocketException` inside it). |
| F2 | Medium | `SuspenseTests.cs:88-100` | Reference reuse with a different amount is tested only against a `Suspense` transaction. Spec 6.2 step 3 applies it to any status: a reference of a `Committed`/`Unwound` transaction with a different amount must give `Conflict(ReferenceReuse)`. Not tested. |
| F3 | Low | `ConcurrencyTests.cs:165` | In `Parallel_mixed_operations_keep_state_consistent_without_deadlocks` the first assertion `ops.Should().NotBeEmpty()` is vacuous; the useful checks follow it (booked, INV-6, journal). Deadlock-freedom is only shown by absence of an exception. Acceptable, but the line carries no meaning. |
| F4 | Low | `SuspenseTests.cs:70`, `SuspenseTests.cs:84`, `CommitUnwindTests.cs:46`, `CommitUnwindTests.cs:135` | Replay of final-state transactions asserts only `Status`, not the whole `Transaction` (reference, amount). Spec 6.2/6.3/6.4 return the transaction itself. |
| F5 | Low | `RollbackDurabilityLoggingTests.cs:178-195` | Logging tests do not cover the `Unwind` operation, `Conflict:FinalState` for Unwind, `LedgerNotFound` for Commit/Unwind/GetLedger/ListTransactions, nor the rule that `Reference`/`AmountMinor` are absent where not available (e.g. Commit has no amount). Spec 10.4 leaves the Commit/Unwind amount open, so the test must not guess; the gap is the missing Unwind/LedgerNotFound entries. |
| F6 | Low | `RollbackDurabilityLoggingTests.cs:72` | `Cancelled_call_does_not_change_state` (RollbackTests) asserts `OperationCanceledException`. Cancellation behavior is not defined in the spec (only `ct` in the contract). Not a spec requirement; keep only if the supervisor accepts it as a contract extension. |
| F7 | Low | `Support.cs:20` | No test that `LedgerMigrator.Migrate` is safe to call repeatedly (spec 10.3) and that the seed ledger exists. The fixture calls it once. E1-03R will check the migrator code, but nothing in the suite would catch a non-repeatable migration. |
| F8 | Info | `docs/reports/backend/task-E1-01.md` | Results section is out of date relative to the current tree (81 red vs 62 red / 19 green, see above). |

## Verdict
ACCEPT.

All flows, outcomes, invariants, concurrency cases, rollback, durability and logging of the spec have tests; assertions are specific; nothing weakened; build is green; red state is runtime-only as AGENTS.md section 3 allows. F1 and F2 should be fixed by the Tester (they change what the suite can prove); they do not block E1-02.

IDs: BR-01..10, NFR-01, NFR-04 (logging), INV-1..8.
