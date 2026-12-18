# E1-01 Tester: engine tests

Covers: BR-01..10, NFR-01 (NFR-04 logging per spec 10.4).

## Plan
- Test project from spec 10 contract only (no `source/**` read).
- Shared PostgreSQL Testcontainer, `LedgerMigrator.Migrate`, ledger seeded by SQL per test.
- Tests grouped: operations, guards, queries, invariants, concurrency, rollback, durability, logging.

## Files changed
- `code/backend/Ledger.Backend.slnx` (folder `/test/`)
- `code/backend/test/Ledger.Backend.Tests/`: `.csproj`, `Usings.cs`, `Support.cs`, `SuspenseTests.cs`, `CommitUnwindTests.cs`, `QueryAndGuardTests.cs`, `InvariantTests.cs`, `ConcurrencyTests.cs`, `RollbackDurabilityLoggingTests.cs`

## Review fixes (docs/reports/review/task-E1-01R.md)
- F1: `Infrastructure_failure_is_an_exception_not_a_union_case` asserts `NpgsqlException`.
- F2: added `Reference_reuse_with_different_amount_is_conflict_in_final_status` (Committed and Unwound).
- F3: removed vacuous `ops.Should().NotBeEmpty()`.
- F4: replay tests in final status compare the whole `Transaction`.
- F5: added `Unwind_outcomes_are_logged`, `Ledger_not_found_is_logged_as_warning_for_every_operation`, `Commit_and_unwind_entries_carry_the_reference`. Amount of Commit/Unwind entries is not asserted (spec 10.4 leaves it open).
- F6: removed `Cancelled_call_does_not_change_state` (cancellation is not in the spec).
- F7: added `MigrationTests` (Migrate twice keeps seed ledger 1 EUR; Migrate does not reset balances).
- F8: results below refreshed.

## Command run + exit code
- `./verify.sh`: exit 1. Restore and build succeed. Tests: 87 total, 19 passed, 68 failed. Failures are runtime (engine methods not implemented yet), expected until E1-04.
- TRX: `TestResults/backend.trx`

## Test list
Pass (19): guard-clause tests, DB constraint tests (INV-1..4, naming/audit columns), `Migrate_is_repeatable_and_keeps_the_seed_ledger`.
Fail (68): all tests that call engine operations or queries. Classes: SuspenseTests, CommitTests, UnwindTests, QueryTests, InvariantTests (INV-5..8), ConcurrencyTests, RollbackTests, DurabilityTests, LoggingTests, MigrationTests (`Migrate_does_not_reset_balances`).

## Deviations from spec
none. Assumptions: framework `net11.0` + `LangVersion preview` (native unions); table/column names quoted PascalCase (`"Ledgers"`); `ClearAllPools` used for durability.

## Not done / known gaps
- Engine tests never ran against a real implementation; their assertions are unverified at runtime.
- NFR-02/03 and HTTP cases from `agents/TESTER.md` are out of scope of this task (no HTTP in stage 1).

## Proposed commit message
E1-01: engine test project (operations, invariants, concurrency, durability, logging)

## Handoff notes
- Backend must match csproj TFM/LangVersion; adjust test csproj if source uses another.
- Docker required for tests.

## Update after review (supervisor)
Final state after the fixes of the stage 1 review findings: `./verify.sh` exit 0, 91 tests, 91 passed, 0 failed, TRX `TestResults/backend.trx`.
Result lines above (81/87 total, red) describe the state before E1-03 and E1-04. Added in the fixes: `Inv7_db_rejects_update_and_delete_of_journal_rows`, `Inv8_db_rejects_a_second_suspense_row_and_a_second_final_row`, `Ledger_without_state_row_is_a_data_error_not_insufficient_funds`, `Seed_ledger_has_id_1_and_the_initial_balances`.
