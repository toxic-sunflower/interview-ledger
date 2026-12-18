# Report HF2-01

- Task ID: HF2-01 (H-01, H-02). Covers: BR-06.
- Plan: change the two defaults in `ApiOptions`; check for repeated defaults; run `./verify.sh`.
- Files changed: `code/backend/source/Ledger.Backend.Api/Validation/ApiOptions.cs` (`MaxReferenceLength` 64 -> 200, `MaxAmountMinor` 100000 -> 1000000000000). No `appsettings*.json` or other source repeats these values.
- Command: `./verify.sh`, exit 0.
- TRX: `TestResults/backend.trx`
- Tests: 91 passed, 0 failed.
- Deviations from spec: none
- Manual check (API + PostgreSQL 16, initial ledger, available 100000): `POST /api/suspenses` amountMinor 150000 -> 409 `insufficient_funds`; 1000000000001 -> 400 `invalid_request`.
- Not done / known gaps: none
- Proposed commit message: `HF2-01: raise default input limits (amount 10^12, reference 200)`
- Handoff notes: none
