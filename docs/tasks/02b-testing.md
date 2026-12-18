# Stage 2.5 Tasks: API tests

Spec: `docs/specs/testing.md`. Libraries: xUnit, FluentAssertions, Testcontainers.

## Order
Each task `<ID>` is followed by its review `<ID>R`. The next task starts only after the review verdict is `ACCEPT`.

T2-01, T2-02, T2-03. Precondition: stage 2 accepted (A2-05). The tests are red until the API and the engine work end to end; the build must pass.

## T2-01 Backend Tester: API functional tests
- Role: Backend Tester. Boundary: `code/backend/test/**`.
- Do not read `code/backend/source/**`.
- Spec sections 2, 3, 4.1, 4.2, 4.3, 4.4.
- Covers: BR-01..10, NFR-03.

## T2-01R Backend Reviewer: review of T2-01
- Role: Backend Reviewer. Read-only.
- Review only the work of T2-01: its items in this file, its report `docs/reports/*/task-T2-01.md` and the files it changed. Check: compliance of the task items with the spec.
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-T2-01R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## T2-02 Backend Tester: load test
- Role: Backend Tester.
- Spec section 5.
- Covers: NFR-02.

## T2-02R Backend Reviewer: review of T2-02
- Role: Backend Reviewer. Read-only.
- Review only the work of T2-02: its items in this file, its report `docs/reports/*/task-T2-02.md` and the files it changed. Check: compliance of the task items with the spec.
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-T2-02R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## T2-03 Backend Reviewer (whole stage)
- Role: Backend Reviewer. Read-only.
- Check that every case of spec section 4 and 5 has a test, that tests assert specific statuses and values, and that tests were not weakened to pass.
- Report: findings (file:line + severity), verdict.
