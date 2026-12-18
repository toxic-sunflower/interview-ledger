# Final Testing and Delivery Specification

Stage 5. Scope: end-to-end browser tests, final verification, README and requirements mapping. Inputs: all other specs.
Source: `docs/CBS_Ledger_Interview_Candidate_BRD_v1_7.docx`, sections 5 and 8.

## 1. Traceability

| ID | Section |
|----|---------|
| FR-01..05 | 3 |
| BRD 8 (README, mapping, TRX) | 4, 5 |
| All BR, NFR | 4 (mapping), 6 |

## 2. UI smoke strings

`UI_EXPECTED` in `./verify.sh` (deploy spec 5.4) is set to: `Booked balance`, `Reserved balance`, `Available balance`, `Reference`, `Amount`, `Create suspense`.

## 3. End-to-end browser tests

- Location `code/e2e/` (Node project, Playwright Test, TypeScript). Written by the Tester.
- Run against the compose stack: UI `http://localhost:3000`, API `http://localhost:8080`.
- Elements are found by the visible labels of the BRD: `Booked balance`, `Reserved balance`, `Available balance`, `Reference`, `Amount`, `Create suspense`, `Commit`, `Unwind`.
- Scenarios:
  - FR-01: the initial page shows €1,000.00 booked, €0.00 reserved, €1,000.00 available (after a clean start).
  - FR-02: create a suspense; balances change; the transaction is listed.
  - FR-03/FR-04: reference, amount, status and the `Commit` and `Unwind` buttons are in the same row; commit and unwind change balances and status; final rows have no buttons.
  - FR-05: insufficient funds, a repeated reference with a different amount and a blank reference each show a meaningful message and leave the balances unchanged; after a page reload the page shows the same state as the API.
  - Replay: creating the same reference and amount twice shows one row.
- Tests use unique references and compare balances as deltas, so they do not need a clean database.
- Run from `./verify.sh` as a new step placed after deploy step 7 and before the final `down` (deploy step 8): `docker run --rm --network host` with the official Playwright image, `code/e2e` mounted, results as JUnit XML in `./TestResults/e2e.xml`. The script prints this path after the TRX path.

## 4. README

`README.md` at the repository root, concise, covering: startup (`docker compose up --build -d`), tests (the Docker-only command `docker compose --profile test run --rm tests` first, then `./verify.sh` for hosts with the .NET SDK; where the TRX and JUnit files are), the SDK version used (`dotnet --version` of the build, .NET 11 with `LangVersion preview`), the unit of the `Amount` field (euros, for example `200.00`; the API takes cents), how to start from a clean ledger (`docker compose down -v`, then up), design decisions (transactions and the `LedgerState` serialization point, idempotency by reference, journal), known limitations. Every command in the README is run once and works.

## 5. Requirements mapping

`docs/requirements-mapping.md`: a table of every BR, NFR and FR with the implementing file or area and the verifying test or verify step. Incomplete items are stated honestly.

## 6. Final review

The Reviewer checks every BR, NFR and FR against the code and the evidence in the mapping, runs `./verify.sh` end to end from a clean state, and gives a verdict.
