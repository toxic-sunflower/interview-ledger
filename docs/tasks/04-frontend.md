# Stage 4 Tasks: Frontend

Spec: `docs/specs/frontend.md`. Libraries: Next.js, React, TypeScript.

## Order
Each task `<ID>` is followed by its review `<ID>R`. The next task starts only after the review verdict is `ACCEPT`.

F4-00 first (stub), then F4-01, F4-02, F4-03, F4-04. The build (`npm run build`) must pass after every task.

## F4-00 Frontend: stub
- Role: Frontend Dev. Boundary: `code/frontend/**`.
- Implement spec section 3.
- Done: `npm ci`, `npm run lint`, `npm run build` succeed; report lists the commands and exit codes.

## F4-00R Frontend Reviewer: review of F4-00
- Role: Frontend Reviewer. Read-only.
- Review only the work of F4-00: its items in this file, its report `docs/reports/*/task-F4-00.md` and the files it changed. Check: compliance of the task items with the spec.
- Run `npm run lint` and `npm run build` in `code/frontend/` and compare with the report. Do not run `./verify.sh`, do not start containers.
- Report: `docs/reports/review/task-F4-00R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## F4-01 Frontend: API client and money
- Role: Frontend Dev.
- Typed API client for the five endpoints, error normalization by `code` (spec 5), conversion of euro strings to cents and of cents to euro display without floating point arithmetic (spec 4.2).
- Covers: FR-05.

## F4-01R Frontend Reviewer: review of F4-01
- Role: Frontend Reviewer. Read-only.
- Review only the work of F4-01: its items in this file, its report `docs/reports/*/task-F4-01.md` and the files it changed. Check: compliance of the task items with the spec.
- Run `npm run lint` and `npm run build` in `code/frontend/` and compare with the report. Do not run `./verify.sh`, do not start containers.
- Report: `docs/reports/review/task-F4-01R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## F4-02 Frontend: balances and transactions
- Role: Frontend Dev.
- Spec 4.1, 4.3, 6, 7.
- Covers: FR-01, FR-03, FR-04.

## F4-02R Frontend Reviewer: review of F4-02
- Role: Frontend Reviewer. Read-only.
- Review only the work of F4-02: its items in this file, its report `docs/reports/*/task-F4-02.md` and the files it changed. Check: compliance of the task items with the spec.
- Run `npm run lint` and `npm run build` in `code/frontend/` and compare with the report. Do not run `./verify.sh`, do not start containers.
- Report: `docs/reports/review/task-F4-02R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## F4-03 Frontend: create form and errors
- Role: Frontend Dev.
- Spec 4.2, 5.
- Covers: FR-02, FR-05.

## F4-03R Frontend Reviewer: review of F4-03
- Role: Frontend Reviewer. Read-only.
- Review only the work of F4-03: its items in this file, its report `docs/reports/*/task-F4-03.md` and the files it changed. Check: compliance of the task items with the spec.
- Run `npm run lint` and `npm run build` in `code/frontend/` and compare with the report. Do not run `./verify.sh`, do not start containers.
- Report: `docs/reports/review/task-F4-03R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## F4-04 Frontend Reviewer (whole stage)
- Role: Frontend Reviewer. Read-only.
- Review spec compliance: exact labels, euro display, buttons only for `Suspense`, error handling without raw bodies, reload after every operation.
- Report: findings (file:line + severity), verdict.
