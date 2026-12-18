# Requirements mapping

Source: `docs/CBS_Ledger_Interview_Candidate_BRD_v1_7.docx`. Paths are relative to the repository root.

Abbreviations:
- Engine: `code/backend/source/Ledger.Backend.Core/` (`LedgerEngine.cs`, `Persistence/`).
- API: `code/backend/source/Ledger.Backend.Api/`.
- Engine tests: `code/backend/test/Ledger.Backend.Tests/*.cs`.
- API tests: `code/backend/test/Ledger.Backend.Tests/Api/*.cs`.
- Frontend: `code/frontend/src/`; frontend tests: `code/frontend/test/`.
- verify steps are the steps of `./verify.sh` (D1 clean start, D2 API smoke, D3 logs, D4 UI smoke, D5 persistence, D6 hard stop, D7 clean install).

## Business requirements

| ID | Implementation | Verification |
|----|----------------|--------------|
| BR-01 Suspense | Engine `LedgerEngine.cs` (suspense), `Persistence/LedgerSql.cs`; API `POST /api/suspenses` | `SuspenseTests.cs`, `Api/EndpointTests.cs`; verify D2 |
| BR-02 Unwind | Engine `LedgerEngine.cs` (unwind); API `POST /api/suspenses/{reference}/unwind` | `CommitUnwindTests.cs`, `Api/EndpointTests.cs` |
| BR-03 Commit | Engine `LedgerEngine.cs` (commit); API `POST /api/suspenses/{reference}/commit` | `CommitUnwindTests.cs`, `Api/EndpointTests.cs`; verify D2 (balances after commit) |
| BR-04 Transaction history | Engine list query in `Persistence/LedgerStore.cs`; API `GET /api/suspenses` | `QueryAndGuardTests.cs`, `Api/EndpointTests.cs`; verify D2 (listed) |
| BR-05 Reference and amount | Engine argument checks; API validators `Validation/Validators.cs`, `Validation/RequestValidation.cs`; money as `long` minor units | `QueryAndGuardTests.cs`, `Api/ValidationTests.cs`; frontend `test/money.test.ts`; verify D2 (blank reference 400) |
| BR-06 No overspend, no negative balance | CHECK constraints in `Persistence/Migrations.cs`; conditional updates in `Persistence/LedgerSql.cs`; engine checks | `InvariantTests.cs`, `Api/EndpointTests.cs`, `Api/ApiConcurrencyTests.cs` (409 `insufficient_funds`, never 400) |
| BR-07 Final states | Engine state checks; API result mapping `Errors/ResultMapper.cs` (404, 409) | `CommitUnwindTests.cs`, `Api/EndpointTests.cs`; verify D2 (404 unknown reference) |
| BR-08 Idempotency | Engine, `reference` as idempotency key; API 200 on replay, 409 on a different amount | `SuspenseTests.cs`, `CommitUnwindTests.cs`, `Api/EndpointTests.cs`; verify D2 (create replay 200) |
| BR-09 Concurrency | One PostgreSQL transaction per operation, serialized on the ledger state row | `ConcurrencyTests.cs`, `Api/ApiConcurrencyTests.cs` |
| BR-10 Persistence and rollback | PostgreSQL volume in `docker-compose.yml`; one transaction per operation; migrations on start | `RollbackDurabilityLoggingTests.cs` (rollback, restart); verify D5 (down/up), D6 (hard stop), D7 (clean install) |

## Non-functional requirements

| ID | Implementation | Verification |
|----|----------------|--------------|
| NFR-01 Recovery | Commit before acknowledgment; `restart: unless-stopped`; API waits for a healthy database (`docker-compose.yml`) | `RollbackDurabilityLoggingTests.cs`; verify D6 (`docker kill` of db and api, state unchanged) |
| NFR-02 Responsiveness | Dapper, one short transaction per operation | `Api/LoadTests.cs` (`Category=Load`: 1000 transactions, 10 workers, p95 under 5 s); run by `./verify.sh` step 3 |
| NFR-03 Robustness | API `Errors/ApiExceptionHandler.cs`, `Errors/ProblemFactory.cs`, `Validation/`; `application/problem+json` without internal details | `Api/ValidationTests.cs`, `Api/RobustnessTests.cs` |
| NFR-04 Diagnostics | Serilog to container output, one entry per operation with `reference` and `outcome` | `RollbackDurabilityLoggingTests.cs`; verify D3 (`docker compose logs api`) |

## Frontend requirements

| ID | Implementation | Verification |
|----|----------------|--------------|
| FR-01 Balances | `app/page.tsx`, `api.ts` | `test/page.test.tsx`; verify D4 (UI strings) |
| FR-02 Create suspense | `app/page.tsx` (form), `money.ts` (euros to minor units) | `test/page.test.tsx`, `test/money.test.ts`; verify D4 |
| FR-03 Transactions and status | `app/page.tsx` (table) | `test/page.test.tsx` |
| FR-04 Commit and unwind | `app/page.tsx` (row actions, only for `Suspense`) | `test/page.test.tsx` |
| FR-05 Errors and state after refresh | `api.ts` (error normalization by `code`); `app/page.tsx` reloads state from the API; no local storage | `test/api.test.ts`, `test/page.test.tsx` |

## Gaps

- Frontend tests (`npm test` in `code/frontend/`) are not part of `./verify.sh`; they run separately.
- FR-01..FR-05 are verified by tests against a mocked `fetch` (jsdom, no browser) and by the UI smoke strings in verify D4. There is no browser end-to-end test.
- NFR-02 is measured on the local machine running `./verify.sh`; the figures are in the test output of the load test.
