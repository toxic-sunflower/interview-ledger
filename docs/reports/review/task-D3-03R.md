# Review D3-03R

Task: D3-03R (`docs/tasks/03-deploy.md`). Spec: `docs/specs/deploy.md` section 5 (steps 1-8) and its rules.

## Findings

1. `verify.sh:1-30` — BLOCKER. `verify.sh` is unchanged from the backend-only version (`git diff HEAD -- verify.sh` is empty; last commit touching it is `d405c38`). It has no deploy steps 1-8 (clean start, API smoke, logs, UI smoke, persistence, hard-stop recovery, clean install, final `docker compose down`). It has no `UI_EXPECTED` variable, no `--wait` timeout, and no cleanup on failure (spec 5, step 8).
2. `docs/reports/integration/task-D3-03.md` — BLOCKER. The report does not exist. The report directory contains only `task-D3-01.md`, `task-D3-02.md` and `task-V-01.md`. There are no recorded checks (`./verify.sh` run, deliberate step break with non-zero exit and failed step name), so the Definition of Done (`AGENTS.md` section 3) is not met.
3. Order — MAJOR. `docs/tasks/03-deploy.md` requires D3-02R to have verdict ACCEPT before D3-03 starts. Check `docs/reports/review/task-D3-02R.md` before D3-03 is re-submitted.

## Run

`./verify.sh` was not run. There is no D3-03 report to compare it with, and the script contains no deploy steps to verify. Running it would only repeat the backend gate.

## Verdict

REJECT. IDs: D3-03, deploy spec 5.1-5.8.

Re-submit after the Integration Dev implements D3-03 and writes `docs/reports/integration/task-D3-03.md`.
