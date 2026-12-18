# Stage 1 Tasks: Ledger Engine

Spec: `docs/specs/ledger_engine.md`. Libraries: Dapper, FluentMigrator, native C# unions, xUnit, FluentAssertions, Testcontainers (PostgreSQL), ILogger + Serilog.

## Order
Each task `<ID>` is followed by its review `<ID>R`. The next task starts only after the review verdict is `ACCEPT`.

V-01 (docs/tasks/00-verify.md), E1-02, E1-01, E1-03, E1-04, E1-05, each task followed by its review `<ID>R`. The build must pass after every task; only tests may be red.

## E1-01 Backend Tester: engine tests
- Precondition: E1-02 is done (contract types exist). If the build fails because a contract type from spec section 10 is missing or differs, STOP and report `BLOCKED`.
- Role: Backend Tester. Boundary: `code/backend/test/**`.
- Do not read `code/backend/source/**`.
- Create the test project and write tests from the spec only: Suspense (created, replay, reference reuse, insufficient funds), argument guard clauses (spec 8), Commit and Unwind (done, replay, not found, final-state conflict), balances (BR-01..03), invariants INV-1..8, concurrency (parallel creates with one reference, parallel commit/unwind on one suspense, many parallel suspenses), rollback leaves state unchanged, durability across reconnect.
- PostgreSQL via Testcontainers.
- Covers: BR-01..10, NFR-01.
- Done: `./verify.sh` builds; tests fail at runtime on unimplemented behavior (expected).

## E1-01R Backend Reviewer: review of E1-01
- Role: Backend Reviewer. Read-only.
- Review only the work of E1-01: its items in this file, its report `docs/reports/*/task-E1-01.md` and the files it changed. Check: every flow, outcome, invariant and concurrency case of the spec has a test, assertions are specific, nothing weakened.
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-E1-01R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## E1-02 Backend: domain
- Role: Backend Dev. Boundary: `code/backend/source/**`.
- Create every public type of spec section 10 in the right project and namespace: enums, records, unions (spec 9), `ILedgerEngine`, `LedgerEngine` (methods throw `NotImplementedException`, guard clauses per spec 8 are implemented), `LedgerMigrator.Migrate` (throws `NotImplementedException`).
- The solution builds and `./verify.sh` builds successfully; the implementation is completed in E1-03 and E1-04.
- Done: `./verify.sh` steps restore and build succeed. Test failures are expected until E1-04 and do not block acceptance.
- Covers: BR-05, BR-07.

## E1-02R Backend Reviewer: review of E1-02
- Role: Backend Reviewer. Read-only.
- Review only the work of E1-02: its items in this file, its report `docs/reports/*/task-E1-02.md` and the files it changed. Check: compliance of the task items with the spec.
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-E1-02R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## E1-03 Backend: persistence and migrations
- Role: Backend Dev.
- FluentMigrator migrations for the four tables with all CHECK constraints and keys (spec 4). Plus the seed migration of the initial ledger (spec 10.3). `LedgerMigrator.Migrate` is implemented here. SQL constants and Dapper calls isolated in persistence in `Ledger.Backend.Core`.
- Covers: BR-04, BR-06, BR-10.
- Done: `./verify.sh` steps restore and build succeed. Remaining test failures are expected until E1-04.

## E1-03R Backend Reviewer: review of E1-03
- Role: Backend Reviewer. Read-only.
- Review only the work of E1-03: its items in this file, its report `docs/reports/*/task-E1-03.md` and the files it changed. Check: migrations and seed (spec 4, 10.3), CHECK constraints and keys, SQL kept in constants, Dapper calls isolated in persistence, `LedgerMigrator.Migrate` repeatable.
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-E1-03R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## E1-04 Backend: engine operations
- Role: Backend Dev.
- Suspense, Commit, Unwind, GetLedger, ListTransactions as in spec 6 and 7, each in one transaction. Logging per spec 9.
- Covers: BR-01..03, BR-07..10, NFR-01, NFR-04.
- Done: E1-01 tests pass, `./verify.sh` exits 0. This is the first task that must exit 0.

## E1-04R Backend Reviewer: review of E1-04
- Role: Backend Reviewer. Read-only.
- Review only the work of E1-04: its items in this file, its report `docs/reports/*/task-E1-04.md` and the files it changed. Check: flows 6.2-6.4 step by step (SQL, order, rollback), concurrency (BR-09), transactions (BR-10), results and logging (spec 9, 10.4).
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-E1-04R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).

## E1-05 Backend Reviewer (whole stage)
- Role: Backend Reviewer. Read-only.
- Review concurrency (BR-09), transactions (BR-10), SQL in constants only, persistence isolation, spec compliance.
- Report: findings (file:line + severity), verdict.
