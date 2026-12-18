# F4-01R Frontend Reviewer: API client and money

## Plan
- Review F4-01's API client and money helpers against the frontend spec.
- Run the required repository verification and frontend lint/build checks.
- Record findings, verdict, and verification evidence.

## Task and coverage
- Task: F4-01R (review of F4-01)
- Covered IDs: FR-05; no NFR IDs are assigned to F4-01.

## Files reviewed
- `code/frontend/src/api.ts`
- `code/frontend/src/money.ts`
- F4-01 report: `docs/reports/frontend/task-F4-01.md`

## Findings
- None.

## Review checks
- Five typed endpoint functions are present; commit and unwind URL-encode the reference.
- API errors are normalized to the spec messages; unknown codes, network failures, and unparsable bodies use the generic message without exposing raw response content.
- Euro-to-cent conversion parses the input string and validates positive safe integer cents; cents-to-euro formatting uses integer string operations without floating-point arithmetic.
- F4-01 report claims match this review's command results.

## Commands and results
- `./verify.sh` — exit 0; 91 tests passed, 0 failed.
- `mise exec node@24.22.3 -- npm run lint` in `code/frontend/` — exit 0.
- `mise exec node@24.22.3 -- npm run build` in `code/frontend/` — exit 0; production build and TypeScript check passed.
- TRX: `/home/serafim/projects/interviews/ledger/TestResults/backend.trx`

## Deviations from spec
- None identified.

## Not done / known gaps
- No standalone frontend unit-test suite is defined for F4-01; API and money edge cases were reviewed by inspection.

## Verdict
- ACCEPT
- IDs: FR-05

## Proposed commit message
`F4-01R: Accept API client and money helpers`

## Handoff notes
- F4-01 is ready for the next frontend task. No source changes were made during review.
