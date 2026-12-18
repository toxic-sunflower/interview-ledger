# Stage 5 Tasks: Final

Spec: `docs/specs/final.md`.

## Order
Each task `<ID>` is followed by its review `<ID>R`. The next task starts only after the review verdict is `ACCEPT`.

S5-01, S5-02, S5-04, S5-05. Preconditions: stages 1-4 accepted.

## S5-01 Integration: UI smoke strings
- Role: Integration Dev. Boundary: `./verify.sh`.
- Set `UI_EXPECTED` per spec 2.
- Done: `./verify.sh` exits 0.

## S5-01R Integration Reviewer: review of S5-01
- Role: Integration Reviewer. Read-only.
- Review only the work of S5-01: its items in this file, its report `docs/reports/*/task-S5-01.md` and the files it changed. Check: compliance of the task items with the spec.
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-S5-01R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## S5-02 Frontend Tester: frontend tests
- Role: Frontend Tester. Boundary: `code/frontend/test/**`, `code/frontend/package.json` (the `test` script and test dependencies only).
- Spec 3. No browser, no containers.
- Done: `npm test` in `code/frontend/` exits 0; `npm run lint` and `npm run build` still succeed.
- Covers: FR-05.

## S5-02R Frontend Reviewer: review of S5-02
- Role: Frontend Reviewer. Read-only.
- Review only the work of S5-02: its items in this file, its report `docs/reports/*/task-S5-02.md` and the files it changed. Check: compliance of the task items with the spec.
- Run `npm test`, `npm run lint` and `npm run build` in `code/frontend/` and compare with the report. Do not run `./verify.sh`, do not start containers.
- Report: `docs/reports/review/task-S5-02R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## S5-04 Integration: README and mapping
- Role: Integration Dev. Boundary: `README.md`, `docs/requirements-mapping.md`.
- Spec 4 and 5.

## S5-04R Integration Reviewer: review of S5-04
- Role: Integration Reviewer. Read-only.
- Review only the work of S5-04: its items in this file, its report `docs/reports/*/task-S5-04.md` and the files it changed. Check: compliance of the task items with the spec.
- Compare `README.md` and `docs/requirements-mapping.md` with the spec and the report. Do not run `./verify.sh`, do not start containers.
- Report: `docs/reports/review/task-S5-04R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## S5-05 Integration Reviewer (whole stage)
- Role: Integration Reviewer. Read-only.
- Spec 6.
- Report: findings (file:line + severity), verdict.
