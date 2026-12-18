# Report HF2-02

- Task: HF2-02 (hotfix H-03). Covers: NFR-04.
- Plan:
  - `/health` is excluded from the request log via `GetLevel` in `UseSerilogRequestLogging`.
  - It gets `Verbose`, which is below the configured minimum `Information`, so no event is written.
  - Other requests keep the default levels: `Information`, or `Error` on an exception or a 5xx.

## Files changed
- `code/backend/source/Ledger.Backend.Api/Program.cs`

## Command run
- `./verify.sh` → exit 0

## TRX
- `TestResults/backend.trx`

## Tests
- 91 passed, 0 failed. No tests were added or changed.

## Deviations from spec
- none

## Not done / known gaps
- No automated test covers the request log.

## Manual check
- API run with `dotnet run` against a temporary Postgres 16 container (removed afterwards).
- `GET /health` → 200, no entry in the console.
- `GET /api/ledger` → 200, console: `HTTP GET /api/ledger responded 200 in 115.5516 ms`.

## Proposed commit message
HF2-02: exclude /health from request logging

## Handoff notes
- The `ApiOptions.cs` change in `git status` predates this task (HF2-01).
