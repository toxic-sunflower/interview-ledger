# E1-04R Review of E1-04

IDs: BR-01..03, BR-07..10, NFR-01, NFR-04.
Reviewed: `docs/reports/backend/task-E1-04.md`, `code/backend/source/Ledger.Backend.Core/LedgerEngine.cs`, `Persistence/LedgerSql.cs`, `Persistence/LedgerStore.cs`.

## Verification
- `./verify.sh`: exit 0. Build 0 warnings, 0 errors. Tests: 87 total, 87 passed, 0 failed. Matches the report.
- TRX: `/home/serafim/projects/interviews/ledger/TestResults/backend.trx`.

## Checks
- Flow 6.2 (`LedgerEngine.cs:80-123`): guards, ledger check, `INSERT ... ON CONFLICT DO NOTHING RETURNING id`, replay/`ReferenceReuse` with rollback, guarded `UPDATE LedgerState ... RETURNING`, rollback on insufficient funds, journal from returned balances, commit. Order and SQL (`LedgerSql.cs:7-35`) match the spec.
- Flow 6.3 (`LedgerEngine.cs:125-167`) and 6.4 (`:169-211`): guarded `UPDATE ... WHERE status = 'Suspense' RETURNING id, amount`; on no row, read, then `NotFound` / `Replayed` / `Conflict(FinalState)` with rollback; then state `UPDATE`, journal, commit. Matches the spec. Replay and conflict statuses are correct for Commit and Unwind.
- Concurrency (BR-09): only DB transactions, default READ COMMITTED. Lock order is `LedgerTransactions` then `LedgerState` in all three operations, so there are no deadlocks. No extra locks or retries.
- Transactions (BR-10, NFR-01): one transaction per operation. Results and logs are produced after `CommitAsync` or `RollbackAsync`. On exception the transaction is disposed and rolled back.
- Reads: GetLedger and ListTransactions are read-only; `ORDER BY id` as in spec 10.2.
- Logging (spec 10.4): template is exact. Outcome names, `Conflict:<Reason>`, and Information/Warning levels are correct. `Reference` and `AmountMinor` are null for queries and where the amount is unknown.
- SQL only in constants (`LedgerSql`). Dapper only in `LedgerStore`. `LedgerEngine` has no SQL.
- Tests: no test files changed by E1-04. The test edits in `git status` come from the E1-01 review fixes (`task-E1-01.md`, section "Review fixes").

## Findings
- F1 (low) `LedgerEngine.cs:98,142,186`: after a conflict the transaction is rolled back before the result, which matches the spec. The `InvalidOperationException` at `:96-97` for a vanished row is unreachable under the spec, so no action.
- F2 (low) `LedgerEngine.cs:60-78`: `ListTransactions` checks the ledger and reads the list as two statements under READ COMMITTED. Both rows are never deleted, so the result is consistent. No action.
- F3 (low) `LedgerEngine.cs:110-116`: a missing `LedgerState` row for an existing ledger is reported as `InsufficientFunds`, since the guarded `UPDATE` returns no row. The seed and the tests always create both rows. No action.
- F4 (info) `git status` does not match the E1-04 report: other modified and untracked files (E1-01 fixes, V-01, reviews E1-02R/E1-03R/V-01R, `verify.sh`) belong to earlier tasks and are not committed. The E1-04 change set itself (`LedgerEngine.cs`) matches the report. The Supervisor must commit these in task order.

No blocker, no major finding.

## Verdict
ACCEPT
