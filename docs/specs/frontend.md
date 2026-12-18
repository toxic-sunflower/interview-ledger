# Frontend Specification

Stage 4 (the stub is built first). Scope: Next.js web application in `code/frontend/`. API contract: `docs/specs/api.md`. Deployment is out of scope.
Source: `docs/CBS_Ledger_Interview_Candidate_BRD_v1_7.docx`, section 5.

## 1. Traceability

| ID | Section |
|----|---------|
| FR-01 | 4.1 |
| FR-02 | 4.2 |
| FR-03 | 4.3 |
| FR-04 | 4.3 |
| FR-05 | 5, 6 |

## 2. Rules

- Next.js (App Router), TypeScript, React. Plain CSS, no UI library.
- `output: 'standalone'` in the Next.js config (needed for the Docker image).
- Served on port 3000.
- The browser calls the API directly. API base URL comes from `NEXT_PUBLIC_API_URL` (default `http://localhost:8080`). It is inlined at build time.
- The UI holds no financial state of its own: all values shown come from the last API response. After every operation the page reloads ledger and transactions from the API.
- Money in the API is cents (`amountMinor`); the UI shows euros.
- Single page at `/`.

## 3. Stub

The stub is the first frontend deliverable. It exists so that deployment can be built and verified before the real UI.
- A buildable Next.js application (`npm ci`, `npm run build`, `npm start` work) with the page title and one `h1` with the text `Ledger`.
- No API calls, no other content.
- Config as in section 2 (standalone output, port 3000, `NEXT_PUBLIC_API_URL` read in a single module `src/config.ts`).
- Commands defined in `package.json`: `build`, `start`, `lint`.

## 4. Page

### 4.1 Balances (FR-01)
Three values with the exact visible labels `Booked balance`, `Reserved balance`, `Available balance`. Each label and its value are identifiable together (label element associated with its value). Values are shown in euros, for example `€1,000.00`. Source: `GET /api/ledger` (`bookedMinor`, `reservedMinor`, `availableMinor`).

### 4.2 Create form (FR-02)
- Input labeled `Reference` (text) and input labeled `Amount` (euros, decimal with up to two digits, for example `200.00`), button with the text `Create suspense`.
- The unit is visible next to the `Amount` input: a separate text `EUR` (not part of the label `Amount`) and the placeholder `0.00`. The BRD does not state the unit; the README states it too.
- Submit calls `POST /api/suspenses` with `amountMinor` = euros converted to integer cents without floating point arithmetic (string parsing).
- Client checks before sending (messages shown next to the field): reference not empty; amount is a positive decimal with at most two fraction digits. Anything else is left to the API.
- After success: the form is cleared, balances and transactions are reloaded.
- A replay (`200`) is treated as success.

### 4.3 Transactions (FR-03, FR-04)
- A table from `GET /api/suspenses`. Each row shows `Reference`, `Amount` (euros) and `Status` (`Suspense`, `Committed`, `Unwound`) together.
- Buttons with the text `Commit` and `Unwind` are in the same row, shown only for status `Suspense`. Final statuses have no buttons.
- Commit calls `POST /api/suspenses/{reference}/commit`; Unwind calls `POST /api/suspenses/{reference}/unwind`. The reference in the path is URL-encoded.
- After success: balances and transactions are reloaded.
- Empty list: the text `No transactions`.

## 5. Errors (FR-05)

- A rejected operation shows a message in a visible alert area (`role="alert"`) until the next operation.
- Messages by API `code`:
  - `insufficient_funds`: `Insufficient funds.`
  - `reference_conflict`: `This reference already exists with a different amount.`
  - `final_state_conflict`: `This transaction is already in a final state.`
  - `not_found`: `Transaction not found.`
  - `invalid_request`: the messages from `errors`, joined; if absent, `Invalid request.`
  - anything else, network failure or unparsable response: `Something went wrong. Try again.`
- No raw response bodies, stack traces or exception text are shown.
- After a failed operation the data is reloaded as well, so the screen reflects the backend state.
- Button double-click: while a request is in flight the controls of the form and of that row are disabled.

## 6. State after refresh

On page load and on browser refresh the page fetches ledger and transactions from the API. No data is cached in `localStorage` or cookies.

## 7. Loading and failure

- Initial load shows `Loading...`.
- If the initial load fails: the alert area shows the generic message and a button with the text `Retry`.

## 8. Verification (frontend part)

- `npm run lint` and `npm run build` in `code/frontend/` succeed.
- Browser-level checks against the full application belong to the final testing stage (labels from section 4).

## 9. Open items

- Whether `verify.sh` runs the frontend commands (deploy stage).
