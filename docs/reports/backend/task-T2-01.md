# Report T2-01: API functional tests

Covers: BR-01..10, NFR-03 (spec `docs/specs/testing.md` sections 2, 3, 4.1-4.4). The load test (section 5, NFR-02) is T2-02 and was added here only as a side effect of the same support code (see Deviations).

## Plan
- Add the API project reference and `Microsoft.AspNetCore.Mvc.Testing` to the test project.
- Write black-box tests in `Api/` over HTTP: in-process `WebApplicationFactory<Program>` + own Testcontainers PostgreSQL, or `LEDGER_API_URL`.
- Run `./verify.sh`, report the red tests.

## Files changed
- `code/backend/test/Ledger.Backend.Tests/Ledger.Backend.Tests.csproj` (API project reference, `Microsoft.AspNetCore.Mvc.Testing` 11.0.0)
- `code/backend/test/Ledger.Backend.Tests/Api/ApiSupport.cs` (fixture, reset to seed, base class, helpers)
- `code/backend/test/Ledger.Backend.Tests/Api/EndpointTests.cs` (4.1)
- `code/backend/test/Ledger.Backend.Tests/Api/ValidationTests.cs` (4.2)
- `code/backend/test/Ledger.Backend.Tests/Api/ApiConcurrencyTests.cs` (4.3)
- `code/backend/test/Ledger.Backend.Tests/Api/RobustnessTests.cs` (4.4)

## Commands
- `./verify.sh` -> exit 1 at step 3 (`dotnet test`): 17 failed, 170 passed, 0 skipped, 187 total. Build passes. Steps D1-D7 were not reached because the test step is red (expected for a Tester task).
- `LEDGER_API_URL` mode was not run (no compose stack started).

## TRX
`TestResults/backend.trx`

## Tests
Failed (runtime assertion failures; the API differs from `api.md`):
- `ValidationTests.Unparsable_amount_is_400_without_field_errors` x11 (`"20000"`, `200.5`, `2e4`, `true`, `false`, `{}`, `{"a":1}`, `[]`, `[20000]`, `9223372036854775808`, `99999999999999999999999999`): the 400 body contains `errors`; api.md sections 4 and 6 say `errors` is absent for an unparsable body.
- `ValidationTests.Wrong_content_type_is_400` x3 (`text/plain`, `application/xml`, `application/x-www-form-urlencoded`): API returns 415; api.md section 4 requires 400 `invalid_request`.
- `ValidationTests.Body_above_limit_is_400_never_500`, `Huge_body_is_400_never_500`: API returns 201 and creates the transaction; api.md section 4 requires 400 for a body above `Api:MaxRequestBodyBytes`.
- `ValidationTests.Aborted_body_is_400_never_500`: API returns 500; api.md section 4 requires 400 `invalid_request`.

Passed: all other tests in `EndpointTests`, `ValidationTests`, `ApiConcurrencyTests`, `RobustnessTests` (79 of 96 in `Ledger.Backend.Tests.Api`). Every API test is implemented per spec 4.1-4.4 and none is skipped in this run (`SeedOnly*` tests are skipped only when `LEDGER_API_URL` is set, as the spec says).

## Deviations from spec
none

## Not done / known gaps
- Tests were not run against the compose stack (`LEDGER_API_URL`).
- Load test (spec section 5) belongs to T2-02 and is not part of this task.

## Backend defects to fix (found by the red tests)
1. Unparsable `amountMinor` (string, fraction, exponent, bool, object, array, above `long`) must give 400 `invalid_request` without `errors`.
2. Wrong or missing-but-present non-JSON `Content-Type` must give 400 `invalid_request`, not 415.
3. `Api:MaxRequestBodyBytes` (4096) is not enforced; must give 400 `invalid_request`.
4. An aborted body (`BadHttpRequestException` while reading) must give 400 `invalid_request`, not 500.

## Proposed commit message
`T2-01: API functional tests`

## Handoff notes
- The 17 red tests are the four backend defects above; a Backend Dev hotfix task is needed. The tests must not be changed.
