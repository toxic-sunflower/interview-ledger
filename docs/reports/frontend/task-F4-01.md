# F4-01 Frontend: API client and money

## Plan
- Add typed models and a client for the five API endpoints.
- Normalize API failures to the frontend's approved user-facing messages.
- Add exact string-based conversion and formatting for euro amounts and cents.

## Task and coverage
- Task: F4-01
- Covered IDs: FR-05; no NFR IDs are assigned to this task.

## Files changed
- `code/frontend/src/api.ts`
- `code/frontend/src/money.ts`

## Commands and results
- `mise exec node@24.22.3 -- npm run lint` — exit 0
- `mise exec node@24.22.3 -- npm run build` — exit 0
- `./verify.sh` — exit 0
- TRX: `/home/serafim/projects/interviews/ledger/TestResults/backend.trx`

The unqualified `npm run lint` and `npm run build` commands initially exited 1 because the mise npm shim had no active Node version. Running them through the installed Node 24 version above succeeded.

## Tests
- Frontend ESLint — pass
- Frontend production build and TypeScript check — pass
- Backend verification suite — 91 passed, 0 failed

## Deviations from spec
- None.

## Not done / known gaps
- No standalone frontend unit-test suite is defined for this task. Browser-level UI checks remain for the later integration stage.

## Proposed commit message
`F4-01: Add frontend API client and money helpers`

## Handoff notes
- UI code can import `getLedger`, `getSuspenses`, `createSuspense`, `commitSuspense`, and `unwindSuspense` from `src/api.ts`.
- Failed requests throw `ApiError`; its `message` is already normalized for display in an alert.
- `eurosToMinor` parses decimal strings without floating-point arithmetic; `minorToEuros` formats integer cents without division or floating-point arithmetic.
