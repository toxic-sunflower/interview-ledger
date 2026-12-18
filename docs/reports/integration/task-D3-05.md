# Report: D3-05 Integration: Docker-only tests and restart policy

## Task ID and covered IDs
- D3-05. Spec `docs/specs/deploy.md` sections 3 and 6. NFR-01, BRD 8.

## Plan
- Add `restart: unless-stopped` to db, api, frontend.
- Add the `tests` service (profile `test`) per spec 6.
- Run the checks of the task.

## Files changed
- `docker-compose.yml`
- `docs/reports/integration/task-D3-05.md`

## Commands run
| Command | Exit | Output |
|---|---|---|
| `docker compose config -q` | 0 | valid |
| `docker compose up --build -d --wait` | 0 | db, api, frontend healthy |
| `PATH=<PATH without dotnet> docker compose --profile test run --rm tests` | 0 | `command -v dotnet` prints nothing on the host; `Passed! Failed: 0, Passed: 91, Total: 91`; `Results File: /src/TestResults/backend.trx` |
| `ls -l TestResults/backend.trx` | 0 | file exists, 122781 bytes |
| `docker kill ledger-api-1`, poll 60 s | - | **FAILED**: container stays `Exited (137)`, `RestartPolicy=unless-stopped` is set |
| `docker start ledger-api-1`, then `kill -9 <host PID of the API process>` (via `docker run --pid=host --privileged alpine`), poll 40 s | 0 | `restarts=1`, `running healthy` within 5 s |
| `docker compose down -v` | 0 | removed |

## TRX path
`./TestResults/backend.trx` (written by the `tests` service on the host).

## Tests
Existing suite through the `tests` service: 91 passed, 0 failed. No tests added. `./verify.sh` was not re-run in full (only compose changed, the `tests` service is not part of it).

## Deviations from spec
- The task check "`docker kill` the API container and confirm it runs again within 60 seconds" does not pass. Docker treats `docker kill` (SIGKILL) as a manual stop and does not apply the restart policy to it. The policy is correct (`unless-stopped`) and restarts the API when its process is killed from outside Docker (crash, OOM, kill of the host PID); this was confirmed. Spec 5.6 is not affected: it recovers with `docker compose up -d --wait`.

## Not done / known gaps
- The literal `docker kill` check cannot pass with Docker's semantics; the task text needs a decision (replace it with a process kill, or drop it).
- The `tests` service creates root-owned files in the repository (`TestResults`, `bin`, `obj`).

## Proposed commit message
`D3-05: restart policy and docker-only tests service`

## Handoff notes
- `docker-compose.yml` is the only code file changed.
