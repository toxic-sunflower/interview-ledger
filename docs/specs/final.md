# Final Testing and Delivery Specification

Stage 5. Scope: end-to-end browser tests, final verification, README and requirements mapping. Inputs: all other specs.
Source: `docs/CBS_Ledger_Interview_Candidate_BRD_v1_7.docx`, sections 5 and 8.

## 1. Traceability

| ID | Section |
|----|---------|
| FR-01..05 | 3 |
| BRD 8 (README, mapping, TRX) | 4, 5 |
| All BR, NFR | 4 (mapping), 6 |

## 2. UI smoke strings

`UI_EXPECTED` in `./verify.sh` (deploy spec 5.4) is set to: `Booked balance`, `Reserved balance`, `Available balance`, `Reference`, `Amount`, `Create suspense`.

## 3. End-to-end browser tests

- Location `code/e2e/` (Node project, Playwright Test, TypeScript). Written by the Tester.
- Run against the compose stack: UI `http://localhost:3000`, API `http://localhost:8080`.
- Elements are found by the visible labels of the BRD: `Booked balance`, `Reserved balance`, `Available balance`, `Reference`, `Amount`, `Create suspense`, `Commit`, `Unwind`.
- Scenarios:
  - FR-01: the initial page shows €1,000.00 booked, €0.00 reserved, €1,000.00 available (after a clean start).
  - FR-02: create a suspense; balances change; the transaction is listed.
  - FR-03/FR-04: reference, amount, status and the `Commit` and `Unwind` buttons are in the same row; commit and unwind change balances and status; final rows have no buttons.
  - FR-05: insufficient funds, a repeated reference with a different amount and a blank reference each show a meaningful message and leave the balances unchanged; after a page reload the page shows the same state as the API.
  - Replay: creating the same reference and amount twice shows one row.
- Tests use unique references and compare balances as deltas, so they do not need a clean database.
- Run from `./verify.sh` as a new step placed after deploy step 7 and before the final `down` (deploy step 8): `docker run --rm --network host` with the official Playwright image, `code/e2e` mounted, results as JUnit XML in `./TestResults/e2e.xml`. The script prints this path after the TRX path.

## 4. README

`README.md` at the repository root, in English, concise (BRD section 8: no extensive documentation). Sections in this order. Every command in the README is considered run and working.

1. **Overview**: one or two sentences: what the system is, the stack (ASP.NET Core, PostgreSQL, Dapper, Next.js).
2. **Requirements**: Docker with Compose; nothing else.
3. **Start**: `docker compose up --build -d --wait`; table of UI `http://localhost:3000`, API `http://localhost:8080`, Swagger UI `http://localhost:8080/swagger`; where the logs are (`docker compose logs api`); `docker compose down` keeps the data.
4. **Clean ledger**: `docker compose down -v`, then `docker compose up --build -d --wait`; the ledger starts at 100000 minor units.
5. **Tests**:
   - Docker only: `docker compose --profile test run --rm tests`; exit code of `dotnet test`; TRX at `./TestResults/backend.trx`.
   - With the .NET SDK on the host: `./verify.sh`; what it runs (backend build and tests, compose stack, API smoke, logs, UI, persistence, recovery after a hard stop, clean install, e2e); TRX at `./TestResults/backend.trx`, e2e JUnit XML at `./TestResults/e2e.xml`.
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
