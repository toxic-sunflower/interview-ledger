# V-01 Integration: verify.sh

Covers: `AGENTS.md` Definition of Done, BRD §8 (repeatable test command, TRX).

## Plan
- Implement `./verify.sh` exactly per `docs/specs/verify.md` (restore, build, test, TRX path).
- Add the guard for a missing test project and the `./TestResults` cleanup.
- Run it from a foreign working directory and report honestly.

## Files changed
- `verify.sh` (new, executable)

## Command run + exit code
- `./verify.sh`: exit 1.
- Restore and build passed. Tests ran: Failed 68, Passed 19, Total 87. Failures are `NotImplementedException` from stubs in `Ledger.Backend.Core/LedgerEngine.cs` (engine not implemented yet).
- TRX: `/home/serafim/projects/interviews/ledger/TestResults/backend.trx`

## Test list
87 total: 19 pass, 68 fail (all failures: `NotImplementedException` in `LedgerEngine`). Per-test list in the TRX.

## Deviations from spec
none.

## Not done / known gaps
- Test-project check takes projects from `dotnet sln list` and looks for `Microsoft.NET.Test.Sdk` or `<IsTestProject>true`.

## Proposed commit message
`V-01: add backend verify.sh gate`

## Handoff notes
- Gate is red until the engine is implemented (E1-02..E1-04).

## Update after review (supervisor)
Final state after the fixes of the stage 1 review findings: `./verify.sh` exit 0, 91 tests, 91 passed, 0 failed, TRX `TestResults/backend.trx`.
The run described above was made before the engine existed (E1-03 and E1-04 were not done yet). The note about lowercase role file names in `AGENTS.md` is obsolete: `AGENTS.md` already uses the `DEVELOPER_*.md` names. The guard for test projects reads the projects listed in the solution (`dotnet sln list`).
