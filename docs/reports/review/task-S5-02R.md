# Review: S5-02 Frontend Tester: frontend tests

## Task and requirements
- S5-02R reviewing S5-02 (`docs/tasks/05-final.md`), per `docs/specs/final.md` section 3.
- Covered requirement: FR-05.

## Plan
- Compare S5-02's report and changed files with final spec section 3.
- Review the money, API client, and page tests for required coverage and setup.
- Run `npm test`, `npm run lint`, and `npm run build` in `code/frontend/`.

## Scope and review
- S5-02 report lists `package.json`, `package-lock.json`, and the three files under `code/frontend/test/` as its changes. These are consistent with the task boundary.
- `code/frontend/src/app/page.tsx` is also modified in the working tree, but the S5-02 report attributes it to S5-01; the S5-01 report independently lists and explains that change. It is not an unreported S5-02 change.
- Test dependencies in `package.json` use exact versions. `npm test` invokes `vitest run`; the money and API tests use the default Node environment, while only `page.test.tsx` opts into jsdom, as allowed by spec section 3.
- Money tests cover euro-string conversion, rejection of invalid inputs, formatting minor units, and round-tripping.
- API tests cover all five endpoints, request method/body/path behavior, code-based error messages, no raw response leakage, and failure handling.
- FR-05 cases are covered: insufficient funds, a repeated reference with a different amount, and a blank reference each produce a meaningful message. The page suite also covers loading/error/empty states, form submission, and row actions.
- No skipped or focused tests found in the reviewed test files.

## Commands run (in `code/frontend/`, via `mise exec node@24.22.3 --`)
- `npm test` → exit 0; 3 files and 100 tests passed. Matches `docs/reports/frontend/task-S5-02.md`.
- `npm run lint` → exit 0. Matches the report.
- `npm run build` → exit 0. Matches the report.

## TRX
- Not applicable; frontend tests are not part of `./verify.sh`. Per role instructions, `./verify.sh` was not run.

## Findings
- None.

## Verdict
**ACCEPT**

## IDs
- S5-02, S5-02R, FR-05
