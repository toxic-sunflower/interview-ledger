# Report: S5-02 Frontend Tester: frontend tests

## Task ID and requirements
- S5-02 (`docs/tasks/05-final.md`), spec `docs/specs/final.md` section 3. Covers FR-05.

## Plan
- Add Vitest (environment `node`) and the `test` script.
- Test `src/money.ts` (conversion, rejection, formatting) and `src/api.ts` (five endpoints, bodies, error normalization) with a mocked `fetch`.
- Run `npm test`, `npm run lint`, `npm run build`.

## Files changed
- `code/frontend/package.json` (`test` script; dev dependencies `vitest`, `jsdom`, `@testing-library/react`, `@testing-library/dom`, `@testing-library/user-event`, all with exact versions, no `^`), `code/frontend/package-lock.json` (regenerated)
- `code/frontend/test/money.test.ts`, `code/frontend/test/api.test.ts`, `code/frontend/test/page.test.tsx` (jsdom, no browser)

## Commands run + exit code
- `npm ci` → exit 0 (lock file in sync with `package.json`)
- `npm test` → exit 0 (3 files, 100 tests passed)
- `npm run lint` → exit 0
- `npm run build` → exit 0
- (run via `mise exec node@24.22.3 --`)

## TRX path
- Not applicable (`./verify.sh` not run; frontend tests are not part of it).

## Test list (all pass)
- money: valid euro strings to cents (incl. max safe integer), invalid strings rejected (empty, 3 fraction digits, negative, zero, exponent, comma, whitespace, overflow), cents to euros formatting, round trip.
- page (`page.test.tsx`, mocked `fetch`): Loading..., balances in euros, empty list, table rows, buttons only for Suspense, initial-load failure and Retry, no localStorage/cookies; create form (EUR/placeholder, cents body, form cleared, blank reference, invalid amounts, field error cleared on edit, 400/409/500 and network errors, alert cleared by next operation, double-submit blocked); row actions (encoded paths, reload, 404/409/500, all controls disabled in flight, second click ignored, reload failure).
- api: five endpoints (URL, method, body), 200 replay, URL-encoded reference, FR-05 messages for `insufficient_funds`, `reference_conflict`, `final_state_conflict`, `not_found`, `internal_error`, unknown code; `invalid_request` joined / fallback; no raw body leakage; network failure; unparsable error and success bodies; non-object bodies.

## Deviations from spec
- none. Spec 3 now allows jsdom for `page.test.tsx` and requires exact versions (done).

## `src/app/page.tsx`
- S5-02 did not change `page.tsx`. The change in the working tree belongs to S5-01 (`docs/reports/integration/task-S5-01.md`): the form, balances and list render regardless of load state, because `./verify.sh` D4 reads only the server HTML. The owner allowed it there. It is kept.
- The page tests run against that version. Review finding S5-02R-1 attributed the file to S5-02 by mistake.
- The tests were written after reading `src/api.ts` and `src/money.ts` on the owner's instruction (signatures were not in the spec).

## Not done / known gaps
- There is no filter or pagination in the UI, so no such race tests.

## Proposed commit message
- `S5-02: frontend tests`

## Handoff notes
- Node via `mise exec node@24.22.3 -- npm ...`.
