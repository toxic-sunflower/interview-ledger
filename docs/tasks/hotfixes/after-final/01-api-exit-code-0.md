# HFF-01 Integration: api exits with code 0 on restart

Finding D5 of the final review. `./verify.sh` fails: the `api` container exited with code 0 during the restart step. The cause is unknown and the failure was not reproduced. Fixing it changes the api code or `docker-compose.yml`, so it is a hotfix.

After this task its review `HFF-01R` follows.

## HFF-01 Integration: find the cause
- Role: Integration Tester. Boundary: read-only on `code/**` and `docker-compose.yml` until the cause is known.
- Run `./verify.sh` repeatedly until the `api` exit with code 0 occurs. Before `docker compose down` in the failed run, save `docker compose logs api` and `docker compose ps -a` to `docs/reports/integration/task-HFF-01.md`.
- Report: the exact step of `verify.sh` where it exits, the last log lines of `api` before the exit, the cause.
- Done: the cause is in the report with the log lines that prove it. No fix is made in this task.

## HFF-01R Integration Reviewer: review of HFF-01
- Role: Integration Reviewer. Read-only.
- Review only the work of HFF-01: its report and the saved logs. Check that the cause follows from the logs.
- Report: `docs/reports/review/task-HFF-01R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## HFF-02 Integration: fix
- Written after HFF-01R is ACCEPT, from its cause.

## HFF-03 Integration: README commands run in the S5-04 report
- Role: Integration Tester. Boundary: `docs/reports/integration/task-S5-04.md`.
- Run every command of `README.md` (start, clean ledger, tests) and write the command, exit code and output tail of each into the report. Spec 4 requires it.
- Done: the report has the run of every README command.
