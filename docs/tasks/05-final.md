# Stage 5 Tasks: Final

Spec: `docs/specs/final.md`.

## Order
Each task `<ID>` is followed by its review `<ID>R`. The next task starts only after the review verdict is `ACCEPT`.

S5-01, S5-02, S5-03, S5-04, S5-05. Preconditions: stages 1-4 accepted.

## S5-01 Integration: UI smoke strings
- Role: Integration Dev. Boundary: `./verify.sh`.
- Set `UI_EXPECTED` per spec 2.
- Done: `./verify.sh` exits 0.

## S5-01R Integration Reviewer: review of S5-01
- Role: Integration Reviewer. Read-only.
- Review only the work of S5-01: its items in this file, its report `docs/reports/*/task-S5-01.md` and the files it changed. Check: compliance of the task items with the spec.
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-S5-01R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## S5-02 Backend Tester: browser tests
- Role: Backend Tester. Boundary: `code/e2e/**`.
- Spec 3, scenarios and labels.
- Covers: FR-01..05.

## S5-02R Integration Reviewer: review of S5-02
- Role: Integration Reviewer. Read-only.
- Review only the work of S5-02: its items in this file, its report `docs/reports/*/task-S5-02.md` and the files it changed. Check: compliance of the task items with the spec.
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-S5-02R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## S5-03 Integration: e2e step in verify.sh
- Role: Integration Dev.
- The e2e step of spec 3 (after deploy step 7, before the final `down`).
- Done: `./verify.sh` exits 0 and prints the JUnit path.

## S5-03R Integration Reviewer: review of S5-03
- Role: Integration Reviewer. Read-only.
- Review only the work of S5-03: its items in this file, its report `docs/reports/*/task-S5-03.md` and the files it changed. Check: compliance of the task items with the spec.
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-S5-03R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## S5-04 Integration: README and mapping
- Role: Integration Dev. Boundary: `README.md`, `docs/requirements-mapping.md`.
- Spec 4 and 5.

## S5-04R Integration Reviewer: review of S5-04
- Role: Integration Reviewer. Read-only.
- Review only the work of S5-04: its items in this file, its report `docs/reports/*/task-S5-04.md` and the files it changed. Check: compliance of the task items with the spec.
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-S5-04R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## S5-05 Integration Reviewer (whole stage)
- Role: Integration Reviewer. Read-only.
- Spec 6.
- Report: findings (file:line + severity), verdict.
