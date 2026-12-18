# Review: S5-01R

Task: S5-01R (review of S5-01), spec `docs/specs/final.md` section 2.

## Checked
- `verify.sh:10`: `UI_EXPECTED=("Booked balance" "Reserved balance" "Available balance" "Reference" "Amount" "Create suspense")` equals the six strings in spec 2, in the same order. The line is unchanged against `HEAD` (already committed).
- `./verify.sh` run by the reviewer: exit 0, all steps including D4 (UI smoke) and D8 passed. TRX: `./TestResults/backend.trx`. This matches the report.
- Report `docs/reports/integration/task-S5-01.md` matches `git diff`: `page.tsx` now renders the form and balances regardless of load state; values are `—` while `ledger` is null; the submit button is disabled while `ledger` is null.

## Findings
1. `code/frontend/src/app/page.tsx:189` (low): the fragment is wrapped in a redundant `{ <>...</> }` JSX expression block. It works; it is only a style leftover.
2. `code/frontend/src/app/page.tsx` (low, process): the file is outside the S5-01 boundary (`./verify.sh`). The report records the deviation and the owner's permission. The change is needed for D4, because curl reads only the server HTML.

## Verdict
ACCEPT

IDs: S5-01, spec `final.md` 2.
