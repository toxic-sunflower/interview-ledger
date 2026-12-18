# E1-02R Review of E1-02

IDs: BR-05, BR-07 (spec 8, 9, 10.1, 10.2, 10.3).

## Checked
- Enums, records, case types: names, namespaces, properties match spec 10.2. All records are `sealed record`.
- Unions: five unions with the case lists from spec 10.2 (`public union ...`, `LangVersion preview`).
- `ILedgerEngine`: five methods, signatures identical to spec 10.1.
- `LedgerEngine`: constructor `(NpgsqlDataSource, ILogger<LedgerEngine>)`; operations throw `NotImplementedException` after guards.
- Guards (spec 8): null reference → `ArgumentNullException`; empty/whitespace → `ArgumentException`; `amountMinor <= 0` and `ledgerId <= 0` → `ArgumentOutOfRangeException`. No database work before guards.
- `LedgerMigrator.Migrate(string)` exists in `Ledger.Backend.Core.Persistence`, public static.

## Command
- `./verify.sh`: exit 1. Restore and build succeed. Step 3: 87 tests, 68 failed, 19 passed. Failures are `NotImplementedException` (expected until E1-04; they do not block E1-02 acceptance).

## Findings
1. `docs/reports/backend/task-E1-02.md` vs actual run — LOW. Report says 81 tests, 81 failed; actual run is 87 tests, 68 failed, 19 passed (tests were changed after the report; the 19 passing include guard tests and ones that pass through the implemented migrator).
2. `code/backend/source/Ledger.Backend.Core/Persistence/LedgerMigrator.cs:7-19` — LOW. Report and task say `Migrate` throws `NotImplementedException`; the file contains a working FluentMigrator implementation. Files `Persistence/LedgerSql.cs`, `LedgerStore.cs`, `Migrations.cs` also exist in the tree and are not listed in the E1-02 report "Files changed". They belong to E1-03. This is more than the task asks, not less. `git status` shows no uncommitted changes in `source/`, so it cannot be told from the tree which task produced them; the report does not match the tree.
3. `code/backend/source/Ledger.Backend.Core/LedgerEngine.cs:18-48` — INFO. Methods are not `async`, so a guard failure throws synchronously from the call instead of returning a faulted `Task`. Spec 8 says "thrown before any database work", which this satisfies; callers using `await` see the same exception.

No HIGH or MEDIUM findings.

## Verdict
ACCEPT.

Condition for the supervisor: the report of E1-02 is stale (findings 1, 2). Fix the report before the commit, or accept the source as it is together with E1-03.
