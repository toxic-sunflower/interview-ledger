# F4-02 Report

Task ID: F4-02  
Covered BR/NFR IDs: FR-01, FR-03, FR-04; no NFR IDs assigned.

## Plan
- Replace the stub page with live balances and transaction data from the API.
- Add commit/unwind actions only for `Suspense` rows, serialize mutations through their readbacks, and reload both resources after every action.
- Implement loading, initial-load retry, normalized alerts, and verify with frontend checks and `./verify.sh`.

## Files changed
- `code/frontend/src/app/page.tsx`
- `code/frontend/src/app/globals.css`
- `code/frontend/src/app/layout.tsx`
- `docs/reports/frontend/task-F4-02.md`

## Commands run and exit codes
- `mise exec node@24.22.3 -- npm run lint` (in `code/frontend/`) — exit 0
- `mise exec node@24.22.3 -- npm run build` (in `code/frontend/`) — exit 0
- `./verify.sh` — exit 0

## TRX
- `/home/serafim/projects/interviews/ledger/TestResults/backend.trx`

## Tests
- Frontend ESLint — PASS
- Frontend production build and TypeScript check — PASS
- Backend verification suite — PASS (91 passed, 0 failed, 0 skipped)
- Diagnostics for `code/frontend/src/app/page.tsx` — no errors or warnings

## Deviations from spec
- None.

## Not done / known gaps
- No browser-level frontend test suite is defined for this task; browser-level UI checks remain for the later integration/testing stage.

## Proposed commit message
`F4-02: Add balances and transaction actions`

## Handoff notes
- The page fetches ledger and suspense transactions together on initial load and retry.
- Commit and unwind are available only for `Suspense`; all mutation controls are disabled while a mutation and its readback are in flight.
- Mutations are serialized through the subsequent reload to prevent an older refresh from overwriting newer API state.
- Both resources are reloaded after successful and rejected actions, and API errors use the normalized `ApiError` message.
- The create form remains for F4-03.
- Unrelated worktree changes were present and left untouched.
