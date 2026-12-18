# Report R-01: README

Task: R-01 (`docs/tasks/readme.md`). Spec: `docs/specs/final.md` section 4. BRD section 8 (README).

## Plan
- Compare `README.md` with spec section 4, fix the differences.
- Run the commands of Start, Clean ledger and Tests.
- Write this report.

## Files changed
- `README.md`: added the `## Overview` heading (spec 4 item 1; review R-01R finding 3). The rest already matched the spec.
- `docs/reports/integration/task-R-01.md`: this report.

## Check (commands and output)

| Command | Exit | Result |
|---------|------|--------|
| `docker compose down -v` | 0 | containers, network and volume `ledger_pgdata` removed |
| `docker compose up --build -d --wait` | 0 | `ledger-db-1`, `ledger-api-1`, `ledger-frontend-1` Healthy |
| `curl http://localhost:3000` | - | HTTP 200 (UI) |
| `curl http://localhost:8080/health` | - | HTTP 200 (API) |
| `curl http://localhost:8080/swagger/index.html` | - | HTTP 200 (Swagger UI) |
| `docker compose logs api` | 0 | Serilog entries, e.g. `HTTP GET /swagger/index.html responded 200` |
| `docker compose down` | 0 | containers removed, volume `ledger_pgdata` still listed (data kept) |
| `docker compose --profile test run --rm tests` | 0 | `Passed! - Failed: 0, Passed: 188, Skipped: 0, Total: 188` |

TRX: `./TestResults/backend.trx` exists (written by the run above, 513211 bytes).
The stack is stopped after the check (`docker compose down`); no containers remain.

## TRX path
`./TestResults/backend.trx` (from `docker compose --profile test run --rm tests`; full `./verify.sh` was not run: not required by this task, which changes only `README.md`).

## Test list
Backend suite: 188 passed, 0 failed.

## Deviations from spec
none

## Not done / known gaps
- The ledger start value (100000 minor units) was not re-read through the API in this run; it is covered by earlier reports and verify steps.

## Proposed commit message
`R-01: README overview heading, check report`

## Handoff notes
- Review findings of R-01R: 1 (missing report) fixed by this report; 2 (uncommitted README) — the earlier README rewrite is already committed in `d4049a5`; the only pending change is the Overview heading; 3 fixed.
