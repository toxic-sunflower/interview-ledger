# Task A2-04: Logging

- Covers: NFR-04 (spec api.md section 9)

## Plan
- Add Serilog.AspNetCore; console sink, level from configuration (default Information).
- Enable request logging (method, path, status, duration) before the exception handler so 500 is logged.
- Keep the global handler's Error-level exception log (already present in `ApiExceptionHandler`).

## Files changed
- `code/backend/source/Ledger.Backend.Api/Ledger.Backend.Api.csproj` (Serilog.AspNetCore 11.0.1)
- `code/backend/source/Ledger.Backend.Api/Program.cs` (`UseSerilog`, `UseSerilogRequestLogging`)
- `code/backend/source/Ledger.Backend.Api/appsettings.json`, `appsettings.Development.json` (`Serilog` section replaces `Logging`)

## Command run
- `./verify.sh` → exit 0

## TRX
- `TestResults/backend.trx`

## Tests
- 91 passed, 0 failed (existing engine tests; API tests are stage 2.5)

## Deviations from spec
none

## Not done / known gaps
- Not checked on a running app (no PostgreSQL started); console output of request entries not observed.

## Proposed commit message
A2-04: Serilog console and request logging

## Handoff notes
- Level: `Serilog:MinimumLevel:Default` (env: `Serilog__MinimumLevel__Default`).
- `Microsoft.AspNetCore` overridden to Warning to avoid duplicating request entries.
