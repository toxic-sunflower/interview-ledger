# Review A2-04R: logging

- Task: A2-04 (NFR-04), spec `docs/specs/api.md` section 9.
- Reviewed: `docs/reports/backend/task-A2-04.md`, `Program.cs`, `appsettings.json`, `appsettings.Development.json`, `Ledger.Backend.Api.csproj`, `Errors/ApiExceptionHandler.cs`.

## Command run
- `./verify.sh` → exit 0. TRX: `TestResults/backend.trx`. 91 passed, 0 failed. Matches the report.

## Spec 9 check
- Serilog to console: `Program.cs:12-14` (`UseSerilog`, `WriteTo.Console()`). OK.
- Level from configuration, default Information: `ReadFrom.Configuration`; `Serilog:MinimumLevel:Default = Information` in both appsettings files. OK.
- One entry per request (method, path, status, duration): `Program.cs:40` `UseSerilogRequestLogging()`, default template contains all four. OK.
- Request logging is before `UseExceptionHandler` (`Program.cs:40-41`), so 500 responses are logged. 400 and error mappings are logged at Information. OK.
- Engine outcomes are not repeated in the API. OK.
- Exceptions from the global handler are logged at Error with the exception: `Errors/ApiExceptionHandler.cs:13`. OK.
- The `Microsoft.AspNetCore: Warning` override does not suppress the Serilog request entries (they use the `Serilog.AspNetCore.RequestLoggingMiddleware` logger). OK.

## Findings
1. `appsettings.json` (diff): `"AllowedHosts": "*"` was removed from the base file and put only into `appsettings.Development.json`. It is not related to logging. The default without the key allows all hosts, so behavior is the same. Severity: low.
2. `Program.cs:38`: `LedgerMigrator.Migrate` runs after `Build()` and its failure is logged only by the default unhandled-exception output, not by a bootstrap Serilog logger. The spec requires only that the application exits with an error. Severity: info.
3. Report gap: the developer did not observe output on a running app. The reviewer did it: the app was started against PostgreSQL 17 in Docker (Production, no launch profile), and requests were sent to `/health`, `GET /api/ledger`, `POST /api/suspenses` with `{}` and `POST /api/suspenses/nope/commit`. Console output has one `HTTP <method> <path> responded <status> in <ms> ms` entry per request (200, 200, 400, 404), plus the engine's own entries; the API does not repeat them. The 500 path was not exercised. Severity: info.
4. `/health` is logged at Information on every call, which is noise in container logs. The spec does not exclude it. Severity: info.

## Deviations from spec
none

## Verdict
ACCEPT

IDs: NFR-04
