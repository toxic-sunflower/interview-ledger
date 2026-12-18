# V-01 Integration: verify.sh

Covers: `AGENTS.md` Definition of Done, BRD §8 (repeatable test command, TRX).

## Plan
- Implement `./verify.sh` exactly per `docs/specs/verify.md` (restore, build, test, TRX path).
- Add the guard for a missing test project and the `./TestResults` cleanup.
- Run it from a foreign working directory and report honestly.

## Files changed
- `verify.sh` (new, executable)

## Command run + exit code
- `cd /tmp && /home/serafim/projects/interviews/ledger/verify.sh`: exit 1.
- Restore passed. Build failed with 12 errors CS0246/CS0234 in `code/backend/test/Ledger.Backend.Tests`: spec 10 contract types (`ILedgerEngine`, `LedgerSnapshot`, `Transaction`, result unions, namespace `Ledger.Backend.Core.Persistence`) do not exist in source yet (E1-02..E1-04). The test step was not reached.
- TRX: none (`./TestResults/backend.trx` not produced).

## Test list
Not executed (build red).

## Deviations from spec
none. Note: `agents/developer-integration.md` named in `AGENTS.md` does not exist; the actual file is `agents/DEVELOPER_INTEGRATION.md` (read instead).

## Not done / known gaps
- The test-project check looks for `Microsoft.NET.Test.Sdk` or `<IsTestProject>true` in any `.csproj` under `code/backend`.
- Test step (Docker/Testcontainers) not verified: not reached.

## Proposed commit message
`V-01: add backend verify.sh gate`

## Handoff notes
- Gate is red until the engine contract from spec 10 is implemented.
- Fix the file name reference in `AGENTS.md` section 1 (lowercase `developer-*.md` vs actual `DEVELOPER_*.md`).
