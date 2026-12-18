# HF2-01 Backend: input limits

Hotfix H-01, H-02 from `docs/HOTFIXES.md`. Spec: `api.md` 4 (limits), BR-06.

After this task its review `HF2-01R` follows; the next task starts only after `ACCEPT`.

## HF2-01 Backend: input limits
- Role: Backend Dev. Boundary: `code/backend/source/**`.
- `Api:MaxAmountMinor` default becomes `1000000000000` and `Api:MaxReferenceLength` default becomes `200` (`Validation/ApiOptions.cs`, and every place where the defaults are repeated, for example `appsettings*.json`).
- An amount above the available funds but within the limit must reach the engine and return 409 `insufficient_funds`; an amount above the limit returns 400.
- Check: start PostgreSQL in Docker and the API against it; `POST /api/suspenses` with `amountMinor` 150000 on the initial ledger must return 409; with 1000000000001 must return 400; a `reference` of 200 characters is accepted, of 201 characters returns 400.
- Done: the check above is run and its output is in the report; `./verify.sh` exits 0.
- Covers: BR-06.

## HF2-01R Backend Reviewer: review of HF2-01
- Role: Backend Reviewer. Read-only.
- Review only the work of HF2-01: its items in this file, its report `docs/reports/*/task-HF2-01.md` and the files it changed. Check against the spec above and the Done line.
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-HF2-01R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).
