# README Task

Spec: `docs/specs/final.md` section 4. Written ahead of stage 5; the requirements mapping stays in S5-04.

After this task its review `R-01R` follows.

## R-01 Integration: README
- Role: Integration Dev. Boundary: `README.md`.
- Write `README.md` exactly as specified in `docs/specs/final.md` section 4: sections 1-8 in that order, with the content listed there. An `README.md` already exists; rewrite it to match the spec.
- Commands for components that do not exist yet (e2e tests, `e2e.xml`) are written as in the spec and are considered working.
- Check: run each command of the sections Start, Clean ledger and Tests that exists now (`docker compose up --build -d --wait`, `docker compose down`, `docker compose down -v`, `docker compose --profile test run --rm tests`) and confirm the stated URLs and the TRX path; stop the stack afterwards.
- Done: the check above is run and its output is in the report; every section of spec 4 is present; no class names in Design decisions.

## R-01R Integration Reviewer: review of R-01
- Role: Integration Reviewer. Read-only.
- Review only the work of R-01: its items in this file, its report `docs/reports/*/task-R-01.md` and `README.md`. Check against `docs/specs/final.md` section 4 and the Done line.
- Report: `docs/reports/review/task-R-01R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).
