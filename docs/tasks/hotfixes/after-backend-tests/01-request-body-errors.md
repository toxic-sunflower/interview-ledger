# HFB-01 Backend: request body errors

Contract fix found by the backend tests. Spec: `api.md` 4 (input validation), 6 (error body). The tests in `code/backend/test/Ledger.Backend.Tests/Api/ValidationTests.cs` are the reference and are not changed.

After this task its review `HFB-01R` follows.

## HFB-01 Backend: request body errors
- Role: Backend Dev. Boundary: `code/backend/source/**`.
- Unparsable amount: a body whose `amountMinor` cannot be deserialized (`"20000"`, `200.5`, `2e4`, `true`, `{}`, `[]`, a number above `long` range) is "body not parsed": 400 `invalid_request` with a generic message and no `errors`, the same as malformed JSON. Test: `Unparsable_amount_is_400_without_field_errors` (11 cases).
- Wrong content type: `text/plain`, `application/xml`, `application/x-www-form-urlencoded` give 400 `invalid_request` with a generic message, not 415. Test: `Wrong_content_type_is_400` (3 cases).
- Body size limit: `Api:MaxRequestBodyBytes` is enforced. A body above the limit (4096 by default) gives 400 `invalid_request`, no transaction is created. Tests: `Body_above_limit_is_400_never_500`, `Huge_body_is_400_never_500`.
- Aborted body: a body that cannot be read (connection aborted, malformed transfer) gives 400 `invalid_request`. `BadHttpRequestException` is handled where the body is parsed and never becomes 500. Test: `Aborted_body_is_400_never_500`.
- Check: start PostgreSQL in Docker and the API against it; `POST /api/suspenses` with each of: `"amountMinor":"20000"`, `200.5`, `2e4`, `true`, `{}`, `[]`, `9223372036854775808` (400 `invalid_request`, no `errors`); content types `text/plain`, `application/xml`, `application/x-www-form-urlencoded` (400); a body of 5000 bytes (400, and `GET` of its reference is 404); a body cut short of its `Content-Length` (400, not 500); a valid body (201). Then `./verify.sh` and the five tests above by name.
- Done: the check above is run and its output is in the report; the five tests pass without any change to the tests; `./verify.sh` exits 0.

## HFB-01R Backend Reviewer: review of HFB-01
- Role: Backend Reviewer. Read-only.
- Review only the work of HFB-01: its items in this file, its report `docs/reports/*/task-HFB-01.md` and the files it changed. Check against `api.md` 4 and 6 and the Done line. Check that the test files are unchanged (`git diff` on `code/backend/test`).
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-HFB-01R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).
