# Report: S5-01 Integration: UI smoke strings

## Task ID and requirements
- S5-01 (`docs/tasks/05-final.md`), spec `docs/specs/final.md` section 2.

## Plan
- Set `UI_EXPECTED` in `./verify.sh` to the six strings from spec 2.
- The first `./verify.sh` run failed at D4: `page.tsx` rendered the labels only after the client loaded data, so the server HTML had only `Loading...`. The owner allowed a frontend change.
- Render the form and the balance labels always (values show `—` until the data arrives), then rerun `./verify.sh`.

## Files changed
- `verify.sh`: `UI_EXPECTED=("Booked balance" "Reserved balance" "Available balance" "Reference" "Amount" "Create suspense")`.
- `code/frontend/src/app/page.tsx`: the create form, the balances and the transactions section are rendered regardless of load state; `Loading...` / `Retry` stay above them; balance values are `—` while `ledger` is null; the submit button is disabled while `ledger` is null.

## Commands run + exit code
- `./verify.sh` → exit 0 (all steps 1-3, D1-D8 passed).
- `npm run lint` in `code/frontend/` → exit 0.
- `npm run build` in `code/frontend/` → exit 0.
- All six strings found in `.next/server/app/index.html`.

## TRX path
- `./TestResults/backend.trx`

## Test list
- Backend tests: pass (via `./verify.sh` step 3). No new tests.

## Deviations from spec
- The frontend was changed outside the S5-01 boundary, with the owner's permission, so that D4 can see the strings in the server HTML.

## Not done / known gaps
- `npm test` does not exist yet (S5-02).

## Proposed commit message
- `S5-01: UI smoke strings`

## Handoff notes
- Node on the host is run with `mise exec node@24.22.3 -- npm ...`.
