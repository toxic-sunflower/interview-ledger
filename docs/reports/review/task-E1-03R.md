# E1-03R Review of E1-03

IDs: BR-04, BR-06, BR-10 (spec 4, 6, 10.3).

## Checked
- `Persistence/Migrations.cs:5-70`: four tables with PK `id`, `created_at`, `updated_at` (`LedgerJournal` without `updated_at`), FKs, `uq_ledgerstate_ledger_id`, CHECKs `booked >= 0`, `reserved >= 0`, `reserved <= booked`, `amount > 0`, `status IN (...)`, `reference <> ''`, unique index `(ledger_id, reference)`. `LedgerJournal` columns match spec 4. Column names are snake_case, table names are PascalCase.
- `Migrations.cs:72-94`: seed inserts `Ledgers` (EUR) and `LedgerState` (booked 100000, reserved 0) once; FluentMigrator version table prevents a second run.
- `LedgerMigrator.cs:7-19`: `MigrateUp` through the runner; repeatable (tests call it twice, `RollbackDurabilityLoggingTests.cs:131-132`).
- `LedgerSql.cs`: all SQL is in constants; statements match spec 6.2-6.6 (`ON CONFLICT DO NOTHING RETURNING id`, guarded `UPDATE ... RETURNING`, `booked - reserved >= @amount`).
- `LedgerStore.cs`: all Dapper calls are here, `internal`, inside the caller's transaction. No SQL or Dapper in `LedgerEngine.cs` (only the `NpgsqlDataSource` field).

## Command
- `./verify.sh`: exit 1. Restore and build succeed. Step 3: 87 tests, 68 failed, 19 passed. Failures are `NotImplementedException` from the engine (expected until E1-04; they do not block E1-03 acceptance).

## Findings
1. `docs/reports/backend/task-E1-03.md` (Command run) — LOW. Report says 81 total, 62 failed; actual run is 87 total, 68 failed, 19 passed. The report is stale.
2. `Migrations.cs:75-83` — LOW. Seed relies on the identity column to produce `id = 1`; spec 10.3 says `id = 1`. On a fresh database the result is the same. The deviation is declared in the report. If the identity sequence was advanced before the seed, the ledger id would differ.
3. `Migrations.cs:16, 55, 57` — INFO. Constraints and index beyond spec 4 (`currency = 'EUR'`, `operation` CHECK, index on `LedgerJournal.transaction_id`). Declared in the report; they do not contradict the spec.
4. `Migrations.cs:10, 46` — INFO. Migrations use `Execute.Sql` with raw SQL inside the migration class, not FluentMigrator's fluent API. The spec does not forbid it; "SQL in constants" (spec 2) concerns persistence methods.
5. `LedgerStore.cs` — INFO. `LedgerStore` is not yet called by the engine (E1-04); the guarded statements and lock order cannot be checked end to end here.
6. `git status` — LOW. `source/` has no uncommitted changes (the files were already committed in the initial commit), so the tree cannot be matched with the report's "Files changed". Same condition as in E1-02R, finding 2.

No HIGH or MEDIUM findings.

## Verdict
ACCEPT.

Condition for the supervisor: update the numbers in the E1-03 report (finding 1) before the commit.
