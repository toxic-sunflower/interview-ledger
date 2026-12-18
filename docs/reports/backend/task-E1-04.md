# E1-04 Backend: engine operations

## Task ID, IDs
E1-04. BR-01..03, BR-07..10, NFR-01, NFR-04.

## Plan
- Implement Suspense, Commit, Unwind, GetLedger, ListTransactions in `LedgerEngine` through `LedgerStore`, one transaction each, order per spec 6.
- Log one entry per outcome with the template of spec 10.4.
- Run `./verify.sh`.

## Files changed
- `code/backend/source/Ledger.Backend.Core/LedgerEngine.cs`

## Command run
- `./verify.sh`: exit 0. Restore and build succeed. Tests: 87 total, 87 passed, 0 failed.

## TRX path
`/home/serafim/projects/interviews/ledger/TestResults/backend.trx`

## Tests
All 87 tests of `Ledger.Backend.Tests` pass. Tests were not modified.

## Deviations from spec
none

## Not done / known gaps
- Log entry `AmountMinor` for Commit/Unwind is absent (null) for `LedgerNotFound` and `NotFound`, where the amount is not available; it is set for Done, Replayed and Conflict.
- Guard clauses throw synchronously (before the returned task), as in E1-02.

## Proposed commit message
E1-04: implement engine operations with logging

## Handoff notes
- Reviewer E1-04R: flows in `LedgerEngine.cs` `SuspenseCoreAsync`, `CommitCoreAsync`, `UnwindCoreAsync`; rollback is explicit on every non-success outcome; GetLedger commits a read-only transaction.
