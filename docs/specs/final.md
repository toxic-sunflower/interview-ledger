# Final Testing and Delivery Specification

Stage 5. Scope: frontend tests, final verification, README and requirements mapping. Inputs: all other specs.
Source: `docs/CBS_Ledger_Interview_Candidate_BRD_v1_7.docx`, sections 5 and 8.

## 1. Traceability

| ID | Section |
|----|---------|
| FR-01..05 | 3 |
| BRD 8 (README, mapping, TRX) | 4, 5 |
| All BR, NFR | 4 (mapping), 6 |

## 2. UI smoke strings

`UI_EXPECTED` in `./verify.sh` (deploy spec 5.4) is set to: `Booked balance`, `Reserved balance`, `Available balance`, `Reference`, `Amount`, `Create suspense`.

## 3. Frontend tests (no browser)

- Location `code/frontend/test/`. Written by the Frontend Tester. Run with `npm test` in `code/frontend/`.
- Runner: Vitest (`vitest run`), TypeScript, environment `node` for money and API client tests; environment `jsdom` (with Testing Library) only for the page tests in `page.test.tsx`. `npm test` runs `vitest run`.
- No browser, no containers, no running API: the tests call the code directly and mock `fetch`. jsdom is not a browser.
- Test dependencies in `package.json` (`vitest`, `jsdom`, `@testing-library/*`) have exact versions, no `^`.
- Scope:
  - Money: conversion of euro strings to minor units and back, without floating point; invalid input is rejected (spec `frontend.md` 4.2).
  - API client: the five endpoints, request bodies, normalization of errors by `code` into meaningful messages, no raw response bodies in messages (spec `frontend.md` 5).
  - FR-05: insufficient funds, a repeated reference with a different amount and a blank reference each produce a meaningful message.
- Not part of `./verify.sh`.

## 4. README

`README.md` at the repository root, in English, concise (BRD section 8: no extensive documentation). Sections in this order. Every command in the README is considered run and working.

1. **Overview**: one or two sentences: what the system is, the stack (ASP.NET Core, PostgreSQL, Dapper, Next.js).
2. **Requirements**: Docker with Compose; nothing else.
3. **Start**: `docker compose up --build -d --wait`; table of UI `http://localhost:3000`, API `http://localhost:8080`, Swagger UI `http://localhost:8080/swagger`; where the logs are (`docker compose logs api`); `docker compose down` keeps the data.
4. **Clean ledger**: `docker compose down -v`, then `docker compose up --build -d --wait`; the ledger starts at 100000 minor units.
5. **Tests**:
   - Docker only: `docker compose --profile test run --rm tests`; exit code of `dotnet test`; TRX at `./TestResults/backend.trx`.
   - With the .NET SDK on the host: `./verify.sh`; what it runs (backend build and tests, compose stack, API smoke, logs, UI, persistence, recovery after a hard stop, clean install); TRX at `./TestResults/backend.trx`.
   - Frontend tests: `npm test` in `code/frontend/` (no browser, no containers).
   - SDK version: .NET 11 (`dotnet --version` of the build), `LangVersion preview`.
6. **Amount units**: the `Amount` field in the UI is in euros (`200.00`); the API takes and returns integer minor units (`amountMinor` 20000 is 200.00 EUR).
7. **Design decisions** (bullets, no class names):
   - One PostgreSQL transaction per operation; no other concurrency mechanism.
   - Concurrent operations are serialized on the ledger state row; invariants (`booked >= 0`, `reserved >= 0`, `reserved <= booked`) are enforced by database CHECK constraints and conditional updates, and duplicated in the engine.
   - `reference` is the idempotency key: a replay of a successful create, commit or unwind has no further financial effect; the same reference with a different amount is rejected with 409.
   - Every successful operation writes a journal row in the same transaction.
   - `Available` is never stored; it is `Booked - Reserved`.
   - Money is `long` minor units; no floats.
   - The engine returns business outcomes as union results, not exceptions; exceptions mean infrastructure failures (500).
   - The schema and the initial ledger are created by migrations when the API starts.
   - Dapper with SQL kept in constants; manual transaction management.
   - API: Minimal API, typed request and error models, FluentValidation, `application/problem+json` errors without internal details, Swagger.
   - Logs go to the container output (Serilog), one entry per operation with the outcome.
   - Restart policy `unless-stopped`; the API waits for a healthy database.
8. **Known limitations**:
   - One ledger, one currency (EUR); no authentication, partial operations, fees, FX or incoming funds (BRD section 3).
   - API limits: body up to 4096 bytes, `reference` up to 200 characters, `amountMinor` up to 10^12.
   - The database password is a local, public value (`ledger`); the database port is not published to the host.
   - The `tests` service runs as root, so `TestResults`, `bin` and `obj` created by it in the repository are owned by root.
   - Frontend and API are served over plain HTTP on localhost; CORS allows `http://localhost:3000` only.

## 5. Requirements mapping

`docs/requirements-mapping.md`: a table of every BR, NFR and FR with the implementing file or area and the verifying test or verify step. Incomplete items are stated honestly.

## 6. Final review

The Reviewer checks every BR, NFR and FR against the code and the evidence in the mapping, runs `./verify.sh` end to end from a clean state, and gives a verdict.
