# verify.sh Specification

Single gate for every task (`AGENTS.md`: Definition of Done). The script grows with the stages; this version covers backend only.

## 1. Contract

- Location: `./verify.sh` at the repository root, executable, `bash`, `set -euo pipefail`.
- Runs from any working directory (it changes to the repository root itself).
- Prints each step name before running it.
- Exit code 0 only if every step succeeded; otherwise the exit code of the first failed step (non-zero).
- No arguments required.

## 2. Steps (current version)

1. `dotnet restore code/backend/Ledger.Backend.slnx`
2. `dotnet build code/backend/Ledger.Backend.slnx --no-restore`
3. `dotnet test code/backend/Ledger.Backend.slnx --no-build --results-directory ./TestResults --logger "trx;LogFileName=backend.trx"`
4. Print the absolute path of `./TestResults/backend.trx`.

Rules:
- `./TestResults` is deleted at the start of each run, so the TRX file is always from the current run.
- If the solution contains no test projects, the script fails with a clear message (a gate without tests proves nothing).
- Docker must be available for tests (Testcontainers); if it is not, the test step fails and the script reports it.

## 3. Later stages

Deploy stage extends the script (compose up, HTTP smoke, persistence down/up, clean install) after these steps. The first four steps and the TRX path output must stay.
