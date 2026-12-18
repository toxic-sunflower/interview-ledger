# HFC-01 Backend: typed request model

Contract fix. Spec: `api.md` 4 (input validation), 6 (error body). Tests in `docs/specs/testing.md` are written against this contract.

After this task its review `HFC-01R` follows; the next task starts only after `ACCEPT`.

## HFC-01 Backend: typed request model
- Role: Backend Dev. Boundary: `code/backend/source/**`.
- The creation request is the model `CreateSuspenseRequest(string Reference, long AmountMinor)` bound by the standard JSON deserializer; FluentValidation validates it (`api.md` 4). Remove `CreateSuspenseInput`, every use of `JsonElement`, and the manual body parsing in `Validation/RequestValidation.cs`.
- Keep the existing behavior from `api.md` 4 that does not depend on the model: wrong content type, empty body, malformed JSON, body size limit and unreadable body give 400 `invalid_request` with a generic message and no `errors`; a body value that cannot be deserialized into the model (for example `"20000"`, `200.5`, `2e4`, `true`, a value above `long` range) gives the same 400.
- Missing or `null` `reference`, and missing `amountMinor`, are reported by the validator with `errors` for that field.
- Check: start PostgreSQL in Docker and the API against it; `POST /api/suspenses` with each of: valid body (201), `"amountMinor":"20000"`, `200.5`, `2e4`, `true`, `9223372036854775808`, malformed JSON, empty body, wrong content type (all 400 `invalid_request`, no `errors`); body without `amountMinor` (400, `errors.amountMinor`); without `reference` (400, `errors.reference`); `amountMinor` 150000 on the initial ledger (409).
- Done: the check above is run and its output is in the report; `grep -rn JsonElement code/backend/source` finds nothing; `./verify.sh` exits 0.

## HFC-01R Backend Reviewer: review of HFC-01
- Role: Backend Reviewer. Read-only.
- Review only the work of HFC-01: its items in this file, its report `docs/reports/*/task-HFC-01.md` and the files it changed. Check against `api.md` 4 and the Done line.
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-HFC-01R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).
