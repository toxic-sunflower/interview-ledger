# Task V-01: verify.sh (backend gate)

Each task `<ID>` is followed by its review `<ID>R`. The next task starts only after the review verdict is `ACCEPT`.

Spec: `docs/specs/verify.md`.

## V-01 Integration: verify.sh
- Role: Integration Dev. Boundary: `./verify.sh`.
- Implement the script exactly as in the spec.
- Run it. Expected result with the current repository state: it runs restore, build and test and reports failures honestly; do not modify anything outside the boundary to make it pass.
- Report the exit code and the TRX path (if produced).
- Covers: `AGENTS.md` Definition of Done, BRD section 8 (repeatable test command, TRX).

## V-01R Integration Reviewer: review of V-01
- Role: Integration Reviewer. Read-only.
- Review only the work of V-01: its items in this file, its report `docs/reports/*/task-V-01.md` and the files it changed. Check: compliance of the task items with the spec.
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-V-01R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).
