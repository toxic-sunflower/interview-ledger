# Task A2-02: endpoints and startup

- Covers: BR-01..04, BR-07, BR-08

## Plan
- Program.cs: DI (`NpgsqlDataSource`, `ILedgerEngine`), CORS, exception handler, migrations before `Run`.
- Five endpoints and `/health`, calling `RequestValidation` and `ResultMapper` from A2-01.
- Port 8080 by default; `./verify.sh`.

## Files changed
- `code/backend/source/Ledger.Backend.Api/Program.cs`

## Command run
- `./verify.sh` → exit 0

## TRX
- `TestResults/backend.trx`

## Tests
- 91 passed, 0 failed (existing engine tests; API tests are stage 2.5)

## Deviations from spec
none

## Not done / known gaps
- `ConnectionStrings:Ledger` is not in appsettings (startup fails without it; set by environment).
- Endpoints are not run against a live database.

## Proposed commit message
A2-02: endpoints, DI, CORS, health, startup migrations

## Handoff notes
- Port 8080 is applied only when `urls`/`http_ports` is not configured.
- `Api:AllowedOrigins` accepts an array or a comma-separated string.
