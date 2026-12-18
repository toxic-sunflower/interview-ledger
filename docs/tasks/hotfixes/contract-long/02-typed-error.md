# HFC-02 Backend: typed error model

Contract fix. Spec: `api.md` 6 (error body). Follows HFC-01R `ACCEPT`.

After this task its review `HFC-02R` follows.

## HFC-02 Backend: typed error model
- Role: Backend Dev. Boundary: `code/backend/source/**`.
- `ErrorResponse` (`Contracts/Dtos.cs`) is the real body of every error response (400, 404, 409, 500), not a documentation-only type. Remove building of error bodies through `ProblemDetails` and `Extensions["code"]` / `Extensions["errors"]` (`Errors/ProblemFactory.cs`, `ServiceCollectionExtensions.cs`, `Errors/ApiExceptionHandler.cs`). Content type stays `application/problem+json`; the JSON shape stays as in `api.md` 6 (field names `type`, `title`, `status`, `code`, `errors`, `traceId`).
- Swagger describes the error responses with `ErrorResponse` (`api.md` 8) without extra documentation-only workarounds.
- Check: start PostgreSQL in Docker and the API against it; call endpoints that return 400 (with and without `errors`), 404, 409 and 500 (if there is no way to cause 500 on a running API, state it in the report); compare each body with the shape in `api.md` 6, and check the content type.
- Done: the check above is run and its output is in the report; no `ProblemDetails` is used to build error bodies (`grep -rn "Extensions\[" code/backend/source` finds nothing); `./verify.sh` exits 0.

## HFC-02R Backend Reviewer: review of HFC-02
- Role: Backend Reviewer. Read-only.
- Review only the work of HFC-02: its items in this file, its report `docs/reports/*/task-HFC-02.md` and the files it changed. Check against `api.md` 6 and the Done line.
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-HFC-02R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).
