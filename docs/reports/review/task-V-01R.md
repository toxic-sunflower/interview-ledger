# Review V-01R: verify.sh

IDs: V-01; `AGENTS.md` Definition of Done, BRD §8; spec `docs/specs/verify.md`.

## Spec compliance (`verify.sh`)
- Location, executable bit, `bash`, `set -euo pipefail` (`verify.sh:1-2`): OK.
- Changes to the repository root itself (`verify.sh:4-5`): OK. Run from `/tmp`, works.
- Step names are printed before each step (`step`, `verify.sh:9`): OK.
- Steps 1-3 match the spec commands exactly (`verify.sh:20,23,26`): OK.
- Step 4 prints the absolute TRX path (`verify.sh:29`): OK.
- `./TestResults` is deleted at the start (`verify.sh:11`): OK.
- Exit code: `set -e` returns the exit code of the first failed command: OK (observed exit 1 from `dotnet test`).
- Missing-test-projects guard with a clear message (`verify.sh:13-17`): present.
- Docker note is in the step 3 title (`verify.sh:25`); a Docker failure surfaces as a `dotnet test` failure: OK.

## Run result (supervisor-style run from `/tmp`)
- Exit code: 1.
- Restore and build passed. Test step ran: Failed 68, Passed 19, Total 87 (mostly `NotImplementedException` from `LedgerEngine`).
- TRX produced: `/home/serafim/projects/interviews/ledger/TestResults/backend.trx`.
- `TestResults/` is ignored by git; `git status` shows no new files from the run.

## Findings
1. `docs/reports/integration/task-V-01.md` (Command run, Test list) — severity MEDIUM. The report says build failed with 12 errors CS0246/CS0234, the test step was not reached and no TRX was produced. The current run builds, runs tests (87) and produces the TRX. The report does not match the actual result; it must be updated with the exit code, test totals and TRX path.
2. `verify.sh:14` — severity LOW. The guard scans all `.csproj` under `code/backend`, not the projects listed in the solution (spec: "if the solution contains no test projects"). A test project outside the solution would pass the guard but not be run. No impact on the current repository.
3. `docs/reports/integration/task-V-01.md` (Handoff notes) — severity LOW. It claims `AGENTS.md` names `agents/developer-*.md` in lowercase; `AGENTS.md:13-17` already uses `DEVELOPER_*.md`. The note is wrong.

## Verdict
ACCEPT for `verify.sh` (compliant with the spec). The red exit code is caused by unimplemented engine behavior, which the task allows. Finding 1 must be fixed in the report before commit.
