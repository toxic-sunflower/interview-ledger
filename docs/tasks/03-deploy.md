# Stage 3 Tasks: Deploy

Spec: `docs/specs/deploy.md`.

## Order
Each task `<ID>` is followed by its review `<ID>R`. The next task starts only after the review verdict is `ACCEPT`.

D3-01, D3-02, D3-03, D3-05, D3-04. Preconditions: stage 2 accepted (A2-05) and frontend stub done (F4-00). The end-to-end smoke in D3-03 needs the working engine (E1-04).

## D3-01 Integration: Dockerfiles
- Role: Integration Dev. Boundary: `code/deploy/**`, `docker-compose.yml`, `./verify.sh`.
- `api.Dockerfile` (the runtime stage installs `curl` for the healthcheck), `frontend.Dockerfile` and their `.dockerignore` files (spec 2, 3).
- Check: `docker build` of both images; run the API image and confirm that `curl --version` works inside it.
- Done: the checks above are run and their output is in the report.

## D3-01R Integration Reviewer: review of D3-01
- Role: Integration Reviewer. Read-only.
- Review only the work of D3-01: its items in this file, its report `docs/reports/*/task-D3-01.md` and the files it changed. Check: compliance of the task items with the spec.
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-D3-01R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## D3-02 Integration: compose
- Role: Integration Dev.
- `docker-compose.yml` with db, api, frontend (spec 3, 4), including the healthcheck of the API (spec 3).
- Check: `docker compose up --build -d --wait` succeeds; `curl http://localhost:8080/health` and `curl http://localhost:3000/` answer 200; `docker compose ps` shows api as healthy; `docker compose down -v` at the end.
- Done: the checks above are run and their output is in the report.

## D3-02R Integration Reviewer: review of D3-02
- Role: Integration Reviewer. Read-only.
- Review only the work of D3-02: its items in this file, its report `docs/reports/*/task-D3-02.md` and the files it changed. Check: compliance of the task items with the spec.
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-D3-02R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## D3-03 Integration: verify.sh extension
- Role: Integration Dev.
- Steps 1-8 of spec section 5 (clean start, API smoke, logs, UI smoke, persistence, recovery after a hard stop, clean install, down).
- Check: run `./verify.sh`; then break one step on purpose (for example stop the stack before the logs step) and confirm that the script exits non-zero and names the failed step.
- Done: the checks above are run and their output is in the report; `./verify.sh` exits 0 on the accepted repository state.

## D3-03R Integration Reviewer: review of D3-03
- Role: Integration Reviewer. Read-only.
- Review only the work of D3-03: its items in this file, its report `docs/reports/*/task-D3-03.md` and the files it changed. Check: compliance of the task items with the spec.
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-D3-03R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## D3-05 Integration: Docker-only tests and restart policy
- Role: Integration Dev. Boundary: `docker-compose.yml`, `code/deploy/**`.
- Add the `restart: unless-stopped` policy to all services and the `tests` service (spec 3 and 6).
- Check: run `docker compose --profile test run --rm tests` with `dotnet` removed from `PATH`; it exits 0 and writes `./TestResults/backend.trx`. Then, in the running stack, kill the API process from outside Docker (`docker run --rm --pid=host --privileged alpine kill -9 $(docker inspect -f '{{.State.Pid}}' <api container>)`; `docker kill` does not work here, Docker treats it as a manual stop and skips the restart policy) and confirm that the container is running and healthy again within 60 seconds.
- Done: the checks above are run and their output is in the report.

## D3-05R Integration Reviewer: review of D3-05
- Role: Integration Reviewer. Read-only.
- Review only the work of D3-05: its items in this file, its report `docs/reports/*/task-D3-05.md` and the files it changed. Check: spec 3 (restart policy) and spec 6 (Docker-only tests).
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-D3-05R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## D3-04 Integration Reviewer (whole stage)
- Role: Integration Reviewer. Read-only.
- Review spec compliance, no secrets other than the documented local values, volume handling, healthchecks, `verify.sh` step order and failure behavior.
- Report: findings (file:line + severity), verdict.
