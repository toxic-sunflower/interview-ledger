# Review HF2-01R

- Task ID: HF2-01R (reviews HF2-01, H-01, H-02). Covers: BR-06.
- Reviewed: `docs/tasks/hotfixes/after-stage-2-api/01-limits.md`, `docs/reports/backend/task-HF2-01.md`, `code/backend/source/Ledger.Backend.Api/Validation/ApiOptions.cs`, spec `docs/specs/api.md` section 4.

## Checks
- `ApiOptions.cs:7` `MaxReferenceLength` = 200, `ApiOptions.cs:8` `MaxAmountMinor` = 1000000000000: match the spec (api.md lines 58, 59).
- Repeated defaults: no `appsettings*.json` or other source file repeats the values; `Validators.cs` and `RequestValidation.cs` read them from `ApiOptions`. Matches the report.
- Only one source file changed; the change stays inside the `code/backend/source/**` boundary.
- `./verify.sh`: exit 0, 91 passed, 0 failed, TRX `TestResults/backend.trx`. Matches the report.
- The manual check from the Done line (150000 -> 409, 1000000000001 -> 400) was not re-run by the reviewer; it is taken from the report. The behavior follows from the validator (`amount > MaxAmountMinor` -> 400, otherwise the engine decides).

## Findings
- none

## Verdict
ACCEPT
