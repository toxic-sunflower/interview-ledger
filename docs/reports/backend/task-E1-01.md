# E1-01 Tester: engine tests

Covers: BR-01..10, NFR-01 (NFR-04 logging per spec 10.4).

## Plan
- Test project from spec 10 contract only (no `source/**` read).
- Shared PostgreSQL Testcontainer, `LedgerMigrator.Migrate`, ledger seeded by SQL per test.
- Tests grouped: operations, guards, queries, invariants, concurrency, rollback, durability, logging.

## Files changed
- `code/backend/Ledger.Backend.slnx` (folder `/test/`)
- `code/backend/test/Ledger.Backend.Tests/`: `.csproj`, `Usings.cs`, `Support.cs`, `SuspenseTests.cs`, `CommitUnwindTests.cs`, `QueryAndGuardTests.cs`, `InvariantTests.cs`, `ConcurrencyTests.cs`, `RollbackDurabilityLoggingTests.cs`

## Command run + exit code
- `./verify.sh`: exit 1. Restore and build succeed (contract types now exist). Tests: 81 total, 0 passed, 81 failed; all fail in `PostgresFixture.InitializeAsync` with `NotImplementedException` from `LedgerMigrator.Migrate` (E1-03 pending). This is the expected red state.
- TRX: `TestResults/backend.trx`

## Test list
All 81 fail (pass: 0) for the reason above. Classes: SuspenseTests, CommitTests, UnwindTests, QueryTests, ArgumentGuardTests, InvariantTests, ConcurrencyTests, RollbackTests, DurabilityTests, LoggingTests. Guard-clause tests also run behind the fixture, so they are red until Migrate exists.

## Deviations from spec
none. Assumptions: framework `net11.0` + `LangVersion preview` (native unions); table/column names quoted PascalCase (`"Ledgers"`); `ClearAllPools` used for durability.

## Not done / known gaps
- Tests never ran against a real implementation; assertions are unverified at runtime.
- NFR-02/03 and HTTP cases from `agents/TESTER.md` are out of scope of this task (no HTTP in stage 1).

## Proposed commit message
E1-01: engine test project (operations, invariants, concurrency, durability, logging)

## Handoff notes
- Backend must match csproj TFM/LangVersion; adjust test csproj if source uses another.
- Docker required for tests.
