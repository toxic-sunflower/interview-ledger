# Report: S5-01 Integration: UI smoke strings

Status: BLOCKED

## Task ID and requirements
- S5-01 (`docs/tasks/05-final.md`), spec `docs/specs/final.md` section 2.

## Plan
- Set `UI_EXPECTED` in `./verify.sh` to the six strings from spec 2.
- Run `./verify.sh`.
- Report the result.

## Files changed
- `verify.sh`: `UI_EXPECTED=("Booked balance" "Reserved balance" "Available balance" "Reference" "Amount" "Create suspense")`.

## Command run + exit code
- `./verify.sh` → exit 1.
- Failed at step `D4. UI smoke`: `UI does not contain 'Booked balance'`.
- Steps 1-3 (restore, build, dotnet test) and D1-D3 passed.

## TRX path
- Not produced for this run: the script stopped at D4 before the final step. The TRX from step 3 is at `./TestResults/backend.trx`.

## Test list
- Not applicable (no tests written in this task).

## Cause
- D4 checks the HTML returned by `curl $UI/`.
- `code/frontend/src/app/page.tsx` has `"use client"` and renders the balances, the form and the labels only after `getLedger()` and `getSuspenses()` finish in `useEffect`.
- The server-rendered HTML contains only `<h1>Ledger</h1>` and `Loading...`.
- The strings from spec 2 are present in `page.tsx` (lines 188, 191, 246, 250, 254), but not in the initial HTML, so a curl-based smoke check cannot see them.

## Deviations from spec
- none in `verify.sh`; the spec value is applied as written.

## Not done / known gaps
- `./verify.sh` does not exit 0, so the Definition of Done is not met.
- The fix is outside the S5-01 boundary (`./verify.sh`). Options for the owner of the decision: change the frontend so the labels are in the server-rendered HTML, or change how D4 reads the UI (spec `deploy.md` 5.4).

## Proposed commit message
- `S5-01: UI smoke strings` (only after the block is resolved)

## Handoff notes
- Containers were stopped by the script's cleanup (`docker compose down`).
