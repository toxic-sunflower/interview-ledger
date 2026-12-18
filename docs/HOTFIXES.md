# Hotfixes

Everything that must be fixed in the code, tests and tasks after the spec review (`docs/reports/spec-review.md`) and the stage 1-2 reviews. The specs are already updated. Each item names the spec section that defines the expected behavior.

## Code (backend API)

| ID | File | Fix | Spec |
|----|------|-----|------|
| H-01 | `code/backend/source/Ledger.Backend.Api/Validation/ApiOptions.cs` | `MaxAmountMinor` default changes from `100000` to `1000000000000`. An amount above the available funds (up to 10^12) must give 409 `insufficient_funds`, not 400. | `api.md` 4 |
| H-02 | same file | `MaxReferenceLength` default changes from `64` to `200`. | `api.md` 4 |
| H-03 | `Program.cs` / Serilog setup | Do not write requests to `/health` to the request log (exclude the path from request logging). | `api.md` 10 |
| H-04 | `appsettings.json` | Restore `"AllowedHosts": "*"` in the base file (it was moved to `appsettings.Development.json` only). | stage 2 review A2-04R F1 |

Tasks for H-01..H-04 and H-10: `docs/tasks/hotfixes/after-stage-2-api/` (HF2-01..HF2-04), prompts in `docs/prompts/hotfixes/after-stage-2-api/`.

Verification of H-01..H-03: `./verify.sh` exits 0; the API tests of stage 2.5 (T2-01) cover the boundary cases below.

| H-10 | `Program.cs` | A middleware before routing answers `POST /api/suspenses//commit` and `//unwind` with 400 `invalid_request` and `errors.reference` (an empty segment matches no route, so routing alone gives 404). | `api.md` 4 |

## Tests to cover (stage 2.5, task T2-01)

- `amountMinor` greater than the available funds and within 10^12 returns 409 `insufficient_funds` (also 150000 and 999999999 on the initial ledger).
- `amountMinor` above `Api:MaxAmountMinor` returns 400.
- A reference of 200 characters is accepted, 201 characters returns 400.
- `/health` is not present in the request log.
- `POST /api/suspenses//commit` and `//unwind` return 400 with `errors.reference`.

## Deploy (stage 3)

| ID | Task | Fix | Spec |
|----|------|-----|------|
| H-05 | D3-02 | `restart: unless-stopped` for db, api and frontend. | `deploy.md` 3 |
| H-06 | D3-05 (new) | Service `tests` (profile `test`) so that the tests run with Docker only: `docker compose --profile test run --rm tests`, TRX in `./TestResults/backend.trx`. | `deploy.md` 6 |
| H-07 | D3-02 | The API receives `ConnectionStrings__Ledger` from compose (it has no default in `appsettings.json`). | `api.md` 10, stage 2 review A2-02R F3 |

## Frontend (stage 4)

| ID | Task | Fix | Spec |
|----|------|-----|------|
| H-08 | F4-03 | The text `EUR` next to the `Amount` input and the placeholder `0.00`; the label stays exactly `Amount`. | `frontend.md` 4.2 |

## README and mapping (stage 5, task S5-04)

| ID | Fix | Spec |
|----|-----|------|
| H-09 | README: Docker-only test command, SDK version, unit of `Amount` (euros), no known limitation for the empty path segment. | `final.md` 4 |

## Accepted, no action

- Guard clauses of the engine throw synchronously, not through the returned task (engine review E1-02R F3).
- The unreachable `InvalidOperationException` after a unique conflict in `SuspenseCoreAsync` (E1-04R F1).
- `Results.Problem` adds `traceId` to error bodies; allowed by `api.md` 6.
- Migration failure at startup is logged by the default host output, not by the bootstrap Serilog logger (A2-04R F2).
