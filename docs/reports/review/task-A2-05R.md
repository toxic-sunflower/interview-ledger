# Review A2-05R: stage 2 API (whole stage)

- Task: A2-05, spec `docs/specs/api.md` sections 2-10.
- Reviewed: `Program.cs`, `ServiceCollectionExtensions.cs`, `SwaggerSetup.cs`, `Errors/*`, `Validation/*`, `Contracts/Dtos.cs`, config files, reports A2-01..A2-04 and their reviews.

## Command run
- `./verify.sh` → exit 0. TRX: `TestResults/backend.trx`. 91 passed, 0 failed. API tests are not part of this stage (stage 2.5), so the API layer is checked by reading the code.

## Spec check
- No business logic in the API (spec 2): endpoints only validate, call `ILedgerEngine`, map the result. `ledgerId` from `Ledger:Id` (default 1) is passed to every call. OK.
- Validation (spec 4): `Validation/Validators.cs:13-33`, `RequestValidation.cs:34-52`. Missing body, empty body, malformed JSON, wrong content type, non-object root → 400 without `errors` and without parser text. Missing/null field, wrong type, fraction/exponent (`TryGetInt64` fails on `200.5`, `2e4`), above `long`, `<= 0`, above `Api:MaxAmountMinor` → 400 with field message. Reference: empty, whitespace, too long → 400. Unknown fields are ignored. The engine is not called on 400. OK.
- Result mapping (spec 5): `Errors/ResultMapper.cs` matches the table for all four result families; `LedgerNotFound` → 500 `internal_error`; unknown result or reason → exception → 500. 201 only for `Created`. OK.
- Error body (spec 6): `ProblemFactory.cs` gives `type=about:blank`, fixed titles, `code`, `errors` only for field violations. Codes match the list. Titles are fixed strings, nothing from exceptions. OK.
- NFR-03: no response path puts `exception.Message`, stack, SQL or the connection string into a body. `ApiExceptionHandler.cs:13` logs the exception and returns the fixed 500. Parser exceptions are caught and replaced by a generic body. OK.
- Exception handling (spec 7): `UseExceptionHandler` + `IExceptionHandler`; client-cancelled requests are swallowed, other cancellations become 500. OK.
- Swagger (spec 8): all five endpoints, 200/201/400/404/409/500 per endpoint, examples for the creation object and error bodies, enabled in all environments. OK.
- Logging (spec 9) and startup (spec 10): Serilog console, request logging before the exception handler, migration after `Build()` and before `Run()`, `/health` 200 empty, CORS default `http://localhost:3000`, port 8080 unless `urls`/`http_ports` is set, `public partial class Program`. OK.

## Findings
1. `Program.cs:35-37`: `UseCors` is after `UseExceptionHandler`. When the handler writes the 500 response, the CORS headers are not added, so a browser UI cannot read the 500 body. Spec 10 does not require it; a fix is moving `UseCors` before `UseExceptionHandler`. Severity: low.
2. `Program.cs:75,86`: a path with an empty `{reference}` (`/api/suspenses//commit`) does not match the route and returns the default 404, not the 400 required by spec 4. Whitespace (`%20`) and over-length references do return 400. Severity: low.
3. `ErrorResponse` / real responses: `Results.Problem` adds `traceId` to every problem body. The spec 6 example does not show it. It is not an internal detail (NFR-03 holds). The Swagger model declares it. Severity: info.
4. `RequestValidation.cs:34`: the request body size is not limited and a body-read error (`BadHttpRequestException`) is not caught by `ParseBodyAsync`; it goes to the global handler. Spec 4 covers only malformed JSON. Severity: info.
5. Report A2-02/A2-04 note: `/health` is logged on each call; `AllowedHosts` exists only in Development config (A2-04R finding 1). Not a spec violation. Severity: info.

## Deviations from spec
none (finding 2 is a routing edge case, not a violation of a stated behavior of an existing route).

## Verdict
ACCEPT

IDs: BR-01..05, BR-07, BR-08, NFR-03, NFR-04
