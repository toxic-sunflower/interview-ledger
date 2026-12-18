# Review A2-03R: Swagger (re-check)

Reviewed: task A2-03, report `docs/reports/backend/task-A2-03.md`, files `Ledger.Backend.Api.csproj`, `SwaggerSetup.cs`, `Program.cs`, plus `ServiceCollectionExtensions.cs` and `Contracts/Dtos.cs` (changed since the first review). Spec: `docs/specs/api.md` section 8.

## Checks
- `./verify.sh` → exit 0, 91 passed, 0 failed.
- Real run (`dotnet run` + PostgreSQL container, Development and Production): app starts, `/swagger/v1/swagger.json` → 200, `/swagger/index.html` → 200.
- Document: five paths, all status codes of spec 3 and 5 present with correct content types (`application/json`, `application/problem+json`). Request body schema and example for the creation object present. `ErrorResponse` schema has `type`, `title`, `status`, `code`, `errors` and an example.
- Previous findings 1 (error schema) and 4 (startup crash) are fixed (`AddProblemDetails()` added, `ErrorResponse` introduced).

## Re-check 2
- `./verify.sh` → exit 0, 91 passed. App starts, document → 200.
- Finding 1 fixed: `TransactionStatus` is `string` enum `Suspense|Committed|Unwound`.
- Finding 2 fixed: `traceId` is in `ErrorResponse`.
- Finding 3 fixed: examples on every error response (400, 404, 409, 500).
- Finding 4 fixed: the "not fetched" gap is removed from the A2-03 report.
- Earlier findings (error schema, startup crash) stay fixed.

## Findings
none open

## Verdict
ACCEPT

IDs: A2-03 (no BR/NFR).
