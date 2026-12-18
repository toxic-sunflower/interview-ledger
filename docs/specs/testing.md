# API Test Specification

Stage 2.5. Scope: functional and load tests of the HTTP API. Contract: `docs/specs/api.md`. Engine behavior: `docs/specs/ledger_engine.md`.
Source: `docs/CBS_Ledger_Interview_Candidate_BRD_v1_7.docx`.

## 1. Traceability

| ID | Section |
|----|---------|
| BR-01..08 | 4.1, 4.2 |
| BR-09 | 4.3 |
| BR-10 | 4.4 |
| NFR-02 | 5 |
| NFR-03 | 4.4 |

## 2. Rules

- Black-box: tests use only the HTTP contract of `api.md`. The Tester does not read `code/backend/source/**`.
- Same test project as the engine tests: `code/backend/test/Ledger.Backend.Tests`, in a separate folder `Api/`. It references the API project (only to host it).
- xUnit, FluentAssertions, Testcontainers (PostgreSQL).

## 3. Test target

- Default: the API hosted in process with `WebApplicationFactory<Program>`, connected to a PostgreSQL Testcontainers instance (one container per test run, shared by the tests).
- If the environment variable `LEDGER_API_URL` is set, tests call that base URL instead (used against the compose stack; the database is then not controlled by the test).
- Before every test the database is reset to the seed state: all rows deleted, identity restarted, `Ledgers` id 1 (EUR) and `LedgerState` booked 100000 / reserved 0 inserted. Not available when `LEDGER_API_URL` is set; then tests use unique references and compare balances as deltas.
- API tests do not run in parallel with each other.
- References are unique per test.

## 4. Functional tests

### 4.1 Endpoints and statuses
- `GET /api/ledger` on the fresh ledger returns exactly the initial object (BRD 7).
- `POST /api/suspenses`: 201 for a new transaction; 200 for a replay with the same reference and amount (also when the transaction is already Committed or Unwound); 409 for the same reference with a different amount; 409 for an amount above available funds; no transaction is created on rejection.
- `GET /api/suspenses`: all created transactions with `reference`, `amountMinor`, `status`.
- Commit and unwind: 200 on success and on replay; 404 for an unknown reference; 409 for commit after unwind and unwind after commit.
- The BRD example: reserve 20000 gives 100000 / 20000 / 80000; unwind restores 100000 / 0 / 100000; commit instead gives 80000 / 0 / 80000.
- Status values are exactly `Suspense`, `Committed`, `Unwound`.

### 4.2 Input validation (400, `invalid_request`)
- Blank reference, whitespace reference, missing reference, `null` reference, reference longer than the limit.
- `reference` of exactly 200 characters is accepted; 201 characters: 400.
- Missing `amountMinor`, `null`, string `"20000"`, `200.5`, `2e4`, `0`, negative, above the limit, above `long` range, `true`, object, array.
- Empty body, no body, malformed JSON, wrong content type.
- Whitespace-only (`%20`) or too long reference in the path of commit and unwind: 400. An empty path segment (`POST /api/suspenses//commit` and `//unwind`): 400 `invalid_request` with `errors.reference`.
- Body above `Api:MaxRequestBodyBytes`, and a body aborted before it is complete: 400 `invalid_request`, never 500.
- `amountMinor` above the available funds but within `Api:MaxAmountMinor` (for example 150000 and 999999999 on the initial ledger) is 409 `insufficient_funds`, never 400 (BR-06).
- Every 400 response has `application/problem+json`, `code` equal to `invalid_request`, and for field errors an `errors` object naming the field.
- After every invalid request the ledger is unchanged.

### 4.3 Concurrency (BR-09)
- 20 parallel creates with the same reference and amount: exactly one 201, all others 200; reserved equals the amount once.
- 20 parallel creates with different references of 10000 each against 100000 available: exactly 10 return 201, the rest 409 `insufficient_funds`; available is 0; no negative balance.
- Parallel commit and unwind (10 of each) on one suspense: all responses are 200 or 409; at least one 200; the final status is either Committed or Unwound, and balances match that final status exactly once.
- Parallel commits (20) on one suspense: all 200; booked decreased once.
- After each concurrency test: reserved equals the sum of Suspense amounts; booked plus nothing else changed beyond committed amounts; available = booked - reserved, none negative.

### 4.4 Robustness and durability
- Error bodies (400, 404, 409, 500) contain none of: `Exception`, `Npgsql`, `at Ledger.`, `SELECT`, `INSERT`, `UPDATE`, connection string text.
- 500 path: when the database is unavailable (stop the container in a dedicated test), the response is 500 `internal_error` with the fixed title, and the service answers normally after the database returns. Skipped when `LEDGER_API_URL` is set.
- Unknown route 404, unsupported method 405.
- With the header `Origin: http://localhost:3000`, error responses (400, 404, 409, 500) carry `Access-Control-Allow-Origin`.
- Durability: after a successful operation, creating a new `WebApplicationFactory` instance on the same database shows the same balances and transactions (restart). Skipped when `LEDGER_API_URL` is set.
- `GET /health` returns 200 and is not written to the request log.

## 5. Load test (NFR-02)

Marked with the xUnit trait `Category=Load`.
- Create 1000 transactions (`amountMinor` 1, unique references) using 10 concurrent workers; every request returns 201.
- During the same run workers also issue `GET /api/ledger` and `GET /api/suspenses` and commit or unwind a share of the created transactions.
- Record the duration of every request. Assertions: no request fails with 5xx; the 95th percentile is below 5 seconds; the total run finishes within 120 seconds.
- Final state: `GET /api/suspenses` returns 1000 transactions; booked and reserved match the expected totals computed from the operations that returned success.
- The test writes the percentile figures (p50, p95, max, requests per second) to the test output.

## 6. Reports

`./verify.sh` runs all tests, including `Category=Load`, and produces `TestResults/backend.trx`. The load figures appear in the test output.
