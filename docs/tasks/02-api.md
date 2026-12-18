# Stage 2 Tasks: API

Spec: `docs/specs/api.md` (engine contract: `docs/specs/ledger_engine.md`, section 10). Libraries: ASP.NET Core minimal API, FluentValidation, Swashbuckle.AspNetCore, Serilog.AspNetCore.

## Order
Each task `<ID>` is followed by its review `<ID>R`. The next task starts only after the review verdict is `ACCEPT`.

A2-01, A2-02, A2-03, A2-04, A2-05. Precondition for all: E1-02 is done (the build passes). Engine behavior needs E1-03 and E1-04; until then API calls fail at runtime, which is expected. API tests are written in stage 2.5.

## A2-01 Backend: validation, mapping, errors
- Role: Backend Dev. Boundary: `code/backend/source/**`.
- Request and response DTOs, FluentValidation validators (spec 4), mapping of engine results to HTTP (spec 5), problem+json error bodies (spec 6), global exception handler (spec 7).
- Covers: BR-05, NFR-03.

## A2-01R Backend Reviewer: review of A2-01
- Role: Backend Reviewer. Read-only.
- Review only the work of A2-01: its items in this file, its report `docs/reports/*/task-A2-01.md` and the files it changed. Check: compliance of the task items with the spec.
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-A2-01R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## A2-02 Backend: endpoints and startup
- Role: Backend Dev.
- The five endpoints (spec 3), DI of `NpgsqlDataSource` and `ILedgerEngine`, configuration (spec 10), migrations at startup, CORS, `/health`, port 8080.
- Covers: BR-01..04, BR-07, BR-08.

## A2-02R Backend Reviewer: review of A2-02
- Role: Backend Reviewer. Read-only.
- Review only the work of A2-02: its items in this file, its report `docs/reports/*/task-A2-02.md` and the files it changed. Check: compliance of the task items with the spec.
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-A2-02R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## A2-03 Backend: Swagger
- Role: Backend Dev.
- OpenAPI document and Swagger UI (spec 8).

## A2-03R Backend Reviewer: review of A2-03
- Role: Backend Reviewer. Read-only.
- Review only the work of A2-03: its items in this file, its report `docs/reports/*/task-A2-03.md` and the files it changed. Check: compliance of the task items with the spec.
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-A2-03R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## A2-04 Backend: logging
- Role: Backend Dev.
- Serilog to console and request logging (spec 9).
- Covers: NFR-04.

## A2-04R Backend Reviewer: review of A2-04
- Role: Backend Reviewer. Read-only.
- Review only the work of A2-04: its items in this file, its report `docs/reports/*/task-A2-04.md` and the files it changed. Check: compliance of the task items with the spec.
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-A2-04R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## A2-FIX Backend: fixes after the stage review
- Role: Backend Dev. Boundary: `code/backend/source/**`.
- Findings of `docs/reports/review/task-A2-05R.md`: CORS middleware before the exception handler (spec 10), body size limit and handling of body read errors as 400 (spec 4). The spec changes for the empty path segment and `traceId` need no code.
- Done: `./verify.sh` exits 0.

## A2-05 Backend Reviewer (whole stage)
- Role: Backend Reviewer. Read-only.
- Review spec compliance, error bodies leak no internals (NFR-03), validation, result mapping, no business logic in the API.
- Report: findings (file:line + severity), verdict.
