# Task A2-01: validation, mapping, errors

- Covers: BR-05, NFR-03 (spec api.md sections 4, 5, 6, 7).

## Plan
- DTOs and FluentValidation validators over raw JSON values (strict integer check, unknown fields ignored).
- Engine result → HTTP mapping and problem+json factory (`code`, `errors`).
- Global `IExceptionHandler` (500 `internal_error`, exception logged at Error).

## Files changed
- `code/backend/source/Ledger.Backend.Api/Ledger.Backend.Api.csproj` (Core reference, FluentValidation 12.2.0, LangVersion preview)
- `Contracts/Dtos.cs`, `Validation/ApiOptions.cs`, `Validation/Validators.cs`, `Validation/RequestValidation.cs`
- `Errors/ProblemFactory.cs`, `Errors/ResultMapper.cs`, `Errors/ApiExceptionHandler.cs`
- `ServiceCollectionExtensions.cs` (`AddApiValidationAndErrors`)

## Command run
- `./verify.sh` → exit 0
- TRX: `TestResults/backend.trx`

## Tests
- Existing 91 tests: pass. API tests are written in stage 2.5; none added.

## Deviations from spec
none

## Not done / known gaps
- Endpoints, DI of engine, `UseExceptionHandler`, `Program` wiring: A2-02.
- Validators and mapper not exercised by tests yet (stage 2.5).

## Proposed commit message
A2-01: API validation, result mapping, problem+json errors, exception handler

## Review fixes
- F1: `TransactionResponse.Status` serialized as string via `JsonStringEnumConverter` on the property.
- F2: test count corrected.

## Handoff notes
- A2-02: call `services.AddApiValidationAndErrors(config)`, `app.UseExceptionHandler()`; in endpoints use `RequestValidation.ReadCreateAsync(request, ct)` / `ValidateReferenceAsync(reference, ct)` (return `.Error` if not `IsValid`), then `ResultMapper.Map(engineResult)`.
- Bad body (not JSON, wrong content type, non-object, empty) → 400 without `errors`.
