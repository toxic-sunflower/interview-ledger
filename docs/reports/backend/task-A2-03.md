# Task A2-03: Swagger

- Covers: spec api.md section 8 (no BR/NFR IDs assigned)

## Plan
- Add Swashbuckle.AspNetCore, enable OpenAPI document and Swagger UI in all environments.
- Describe the five endpoints: summaries, request body, every status code of spec 3 and 5.
- Examples for the creation object and the error body.

## Files changed
- `code/backend/source/Ledger.Backend.Api/Ledger.Backend.Api.csproj`
- `code/backend/source/Ledger.Backend.Api/SwaggerSetup.cs` (new)
- `code/backend/source/Ledger.Backend.Api/Program.cs`
- `code/backend/source/Ledger.Backend.Api/ServiceCollectionExtensions.cs` (`AddProblemDetails()`: fixes startup failure of `UseExceptionHandler`)
- `code/backend/source/Ledger.Backend.Api/Contracts/Dtos.cs` (`ErrorResponse` with `code`, `errors`)

## Command run
- `./verify.sh` → exit 0

## TRX
- `TestResults/backend.trx`

## Tests
- 91 passed, 0 failed (existing engine tests; API tests are stage 2.5)

## Deviations from spec
none

## Not done / known gaps
- Problem+json bodies carry `traceId` (added by ASP.NET Core); declared as optional in `ErrorResponse`, not in spec section 6.
- `/health` is excluded from the document (not one of the five endpoints).

## Proposed commit message
A2-03: Swagger document and UI

## Handoff notes
- Document: `/swagger/v1/swagger.json`, UI: `/swagger`.
- Error responses are declared with `ProducesProblem` (`application/problem+json`).

## Review fixes (A2-03R)
- Startup crash: added `AddProblemDetails()`.
- Error schema `ErrorResponse` declares `code` and `errors`; per-status examples (400 with `errors`, 404, 409, 500) and `code` values in response descriptions.
- Checked on a running app with temporary PostgreSQL: `/swagger/index.html` 200, `swagger.json` lists 4 paths, invalid POST returns 400 problem+json, `GET /api/ledger` returns 200.

## Review fixes (second round)
- `TransactionStatus` is documented as string enum `Suspense|Committed|Unwound` (schema filter); checked in the served `swagger.json`.
- `traceId` declared in `ErrorResponse`.
- 400 example with `errors` exists (added in first round).
