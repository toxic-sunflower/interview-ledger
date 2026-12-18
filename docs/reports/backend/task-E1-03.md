# E1-03 Backend: persistence and migrations

Covers: BR-04, BR-06, BR-10.

## Plan
- FluentMigrator: schema migration (four tables, keys, CHECKs, unique index) and seed migration (ledger id 1, EUR, booked 100000, reserved 0).
- `LedgerMigrator.Migrate` runs `MigrateUp` through the FluentMigrator runner (repeatable, applied once per database).
- Persistence in Core: SQL text in `LedgerSql` constants, Dapper calls in `LedgerStore` (spec 6 statements), for use by E1-04.

## Files changed
- `code/backend/source/Ledger.Backend.Core/Persistence/Migrations.cs` (new)
- `code/backend/source/Ledger.Backend.Core/Persistence/LedgerMigrator.cs`
- `code/backend/source/Ledger.Backend.Core/Persistence/LedgerSql.cs` (new)
- `code/backend/source/Ledger.Backend.Core/Persistence/LedgerStore.cs` (new)

## Command run + exit code
- `./verify.sh`: exit 1. restore and build succeed; step 3: 81 total, 19 passed, 62 failed.

## TRX path
`/home/serafim/projects/interviews/ledger/TestResults/backend.trx`

## Test list
19 pass (schema, constraints, guard clauses). 62 fail at runtime with `NotImplementedException` from engine operations (expected until E1-04).

## Deviations from spec
- Seed row gets `id = 1` from the identity column on a fresh database (not an explicit value), so the sequence does not collide with rows tests insert without id.

## Not done / known gaps
- Engine operations, logging: E1-04. `LedgerStore` is not yet called by `LedgerEngine`.

## Proposed commit message
E1-03: FluentMigrator schema and seed, LedgerMigrator, SQL constants and Dapper store

## Handoff notes
- `LedgerStore` methods take an open connection and transaction; the engine owns the transaction.
- Table names are quoted PascalCase in SQL; `LedgerJournal` has no `updated_at`.
- Extra constraints beyond spec 4: `Ledgers.currency = 'EUR'`, `LedgerJournal.operation` CHECK, index on `LedgerJournal.transaction_id`.

## Update after review (supervisor)
Final state after the fixes of the stage 1 review findings: `./verify.sh` exit 0, 91 tests, 91 passed, 0 failed, TRX `TestResults/backend.trx`.
Numbers above (81 total, 62 failed) are from the moment of E1-03. Changes made after the review: the seed migration inserts the ledger with explicit `id = 1` (`OVERRIDING SYSTEM VALUE`) and moves the identity sequence after it; new migration `M003_JournalIntegrity` adds two partial unique indexes on `LedgerJournal (transaction_id)` (one `Suspense` row, at most one `Commit`/`Unwind` row) and a trigger that rejects UPDATE and DELETE on `LedgerJournal`.
