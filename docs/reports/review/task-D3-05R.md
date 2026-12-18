# Review: D3-05 Docker-only tests and restart policy

## Scope
Task D3-05 (`docs/tasks/03-deploy.md`), report `docs/reports/integration/task-D3-05.md`, `docker-compose.yml`. Spec `docs/specs/deploy.md` sections 3 and 6.

## Checks
| Item | Result |
|---|---|
| Spec 3: `restart: unless-stopped` on db, api, frontend | OK (`docker-compose.yml:3`, `:17`, `:37`) |
| Spec 6: `tests` service, profile `test`, image `dotnet/sdk:11.0`, `/src` mount, docker socket, `extra_hosts`, both Testcontainers variables | OK (`docker-compose.yml:46-58`) |
| Spec 6: command `dotnet test code/backend/Ledger.Backend.slnx --results-directory /src/TestResults --logger "trx;LogFileName=backend.trx"` | OK, identical |
| Spec 3: db port not published | OK |
| `./verify.sh` | exit 0, prints `./TestResults/backend.trx` last; matches the report (the report did not run it, which is acceptable: only compose changed) |
| `git status` vs report | The report lists `docker-compose.yml` and the report. `docs/tasks/03-deploy.md` is also modified (the check text of D3-05 was replaced with the process kill); this is a supervisor edit and matches the report's deviation note. |

The Docker-only test run and the process-kill restart check were not re-executed by this review. They are taken from the report, which gives commands, exit codes and results (91 passed, `restarts=1`, running healthy within 5 s).

## Findings
1. Low, `docs/reports/integration/task-D3-05.md`: the "Deviations" section still describes the old `docker kill` check as failed. The task text now prescribes the process kill, which passed, so the deviation is resolved. The report is accurate for what was run.
2. Low, `docker-compose.yml:46-58`: the `tests` service runs as root, so `TestResults`, `bin`, `obj` become root-owned on the host (the report notes it). Not a spec violation. No spec change is requested.

No High or Medium findings.

## Verdict
ACCEPT

IDs: D3-05, NFR-01, BRD 8.
