# E1-02 Backend: domain

Covers: BR-05, BR-07.

## Plan
- Domain: enums, records, native unions (spec 10.2).
- Core: `ILedgerEngine`, `LedgerEngine` (guards per spec 8, operations throw `NotImplementedException`), `LedgerMigrator.Migrate` (throws).
- Packages in Core: Npgsql, Dapper, FluentMigrator.Runner.Postgres, Logging.Abstractions; `LangVersion preview` in Core and Domain.

## Files changed
- `code/backend/source/Ledger.Backend.Domain/`: `Types.cs`, `Results.cs`, `.csproj`; `Class1.cs` removed
- `code/backend/source/Ledger.Backend.Core/`: `ILedgerEngine.cs`, `LedgerEngine.cs`, `Persistence/LedgerMigrator.cs`, `.csproj`; `Class1.cs` removed

## Command run + exit code
- `dotnet build code/backend/Ledger.Backend.slnx`: exit 0, 0 errors.
- `./verify.sh`: exit 1. Build and restore pass; step 3 fails at runtime: 81 failed, 0 passed (`NotImplementedException`, expected until E1-03/E1-04).

## TRX path
`/home/serafim/projects/interviews/ledger/TestResults/backend.trx`

## Test list
81 total, 81 fail at runtime on unimplemented behavior (expected). Guard-clause tests also run through the migrator and fail until E1-03.

## Deviations from spec
none

## Not done / known gaps
- Persistence, migrations, operations, logging: E1-03, E1-04.
- `verify.sh` exit 0 is reachable only after E1-04.

## Proposed commit message
E1-02: domain types, unions, engine skeleton with guard clauses

## Handoff notes
- Unions use `public union X(A, B);` (C# preview, `LangVersion preview`).
- Guards run synchronously before any database work, in order: reference null, reference blank, amount, ledgerId.

## Update after review (supervisor)
Final state after the fixes of the stage 1 review findings: `./verify.sh` exit 0, 91 tests, 91 passed, 0 failed, TRX `TestResults/backend.trx`.
Numbers above (81 total, 81 failed) are from the moment of E1-02. `LedgerMigrator.Migrate` and the files `Persistence/LedgerSql.cs`, `LedgerStore.cs`, `Migrations.cs` belong to E1-03; the engine operations belong to E1-04.
