# Spec review against the BRD

Reviewed: `docs/specs/*.md` against `docs/CBS_Ledger_Interview_Candidate_BRD_v1_7.docx` (BR-01..10, NFR-01..04, FR-01..05, sections 6, 7, 8). Not reviewed: code.

## Covered without findings
- BR-01..BR-04, BR-07..BR-10 and the idempotency rules (engine spec 6.2-6.4, 7).
- Fixed HTTP contract of BRD section 7: paths, status codes 200/201/400/404/409, ledger and transaction objects (api spec 3, 5).
- NFR-01 (durable commit before the response), NFR-02 (testing spec 5), NFR-03 (api spec 6, 7), NFR-04 (engine spec 10.4, api spec 9).
- FR-01..FR-05 and the visible labels (frontend spec 4, 5, final spec 3).
- Initial balance €1,000.00 on a fresh installation (seed migration), ports 3000 and 8080, `docker compose up --build -d` (deploy spec).

## Findings

| # | Severity | Spec | Finding |
|---|----------|------|---------|
| S1 | High | `api.md` 4 (`Api:MaxAmountMinor` default 100000) | BR-06 says a suspense that exceeds available funds is rejected with 409 (BRD 7: "insufficient funds" is 409). With the limit equal to the initial balance, an evaluator that sends 150000 or 999999999 gets 400 instead of 409. The BRD lists 400 only for a non-integer or non-positive `amountMinor`. The limit must be far above any realistic balance (the upper bound only protects against overflow). |
| S2 | High | `deploy.md` 5, BRD 8 | BRD 8: "The evaluation environment provides Docker and Compose; document how to run tests using the supplied setup." `verify.sh` runs `dotnet test` on the host, which needs the .NET 11 SDK. The evaluator may have only Docker. There is no test command that needs only Docker. |
| S3 | Medium | `deploy.md` 3 | NFR-01 asks for recovery from unexpected interruptions. No restart policy is defined for the services, so a crashed API stays down. |
| S4 | Medium | `frontend.md` 4.2 | The BRD names the input `Amount` but does not state the unit. The spec takes euros (`200.00`). An automated browser check that types `20000` meaning cents would create €20,000.00 and get 409. The unit must be stated in the README and next to the field. |
| S5 | Low | `api.md` 4 | `Api:MaxReferenceLength` default 64. The BRD says only "non-empty, unique". Evaluation references are "unique, URL-safe strings"; UUID-based ones fit, but a larger default (for example 200) removes the risk. |
| S6 | Low | `api.md` 4 | An empty path segment (`/api/suspenses//commit`) returns 404, the BRD asks 400 for a blank reference. A route cannot match an empty segment, so this is a documented, unavoidable difference. |
| S7 | Low | `final.md` 4 | README must also state how to run the tests with Docker only (see S2) and the euro unit of the amount field (see S4). |
| S8 | Info | `ledger_engine.md` 2 | The solution targets `net11.0` with `LangVersion preview` (native unions). The images `mcr.microsoft.com/dotnet/sdk:11.0` and `aspnet:11.0` exist, so the Docker build is possible. The risk is that a preview language feature depends on the SDK build; the README should name the SDK version used. |

## Resolution
S1-S8 are resolved in the specs (`api.md` 4 and 10, `deploy.md` 3 and 6, `frontend.md` 4.2, `final.md` 4, `testing.md` 4.2 and 4.4). Code fixes that follow from them are the tasks in `docs/tasks/hotfixes/after-stage-2-api/`; the deploy, frontend and README parts are in the specs and tasks of stages 3, 4 and 5. S6 and S8 are documented as accepted differences.

## Decisions taken
- S1: `Api:MaxAmountMinor` default is 10^12 minor units (overflow guard only); amounts above the available funds give 409.
- S2: a Compose service `tests` (profile `test`) runs the tests with Docker only.
- S3: `restart: unless-stopped` for all services.
- S4: `Amount` is in euros, the unit is shown next to the field and stated in the README.
- S5: `Api:MaxReferenceLength` default is 200.
