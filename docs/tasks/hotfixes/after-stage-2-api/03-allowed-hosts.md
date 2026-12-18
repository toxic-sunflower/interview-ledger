# HF2-03 Backend: AllowedHosts in the base settings

Hotfix H-04 from `docs/HOTFIXES.md`. Spec: `api.md` 10 (configuration), stage 2 review A2-04R finding 1.

After this task its review `HF2-03R` follows; the next task starts only after `ACCEPT`.

## HF2-03 Backend: AllowedHosts in the base settings
- Role: Backend Dev. Boundary: `code/backend/source/**`.
- `"AllowedHosts": "*"` is present in `appsettings.json` (it was moved to `appsettings.Development.json` only). Nothing else changes.
- Check: `grep AllowedHosts` shows the key in `appsettings.json`.
- Done: the check above is run; `./verify.sh` exits 0.

## HF2-03R Backend Reviewer: review of HF2-03
- Role: Backend Reviewer. Read-only.
- Review only the work of HF2-03: its items in this file, its report `docs/reports/*/task-HF2-03.md` and the files it changed. Check against the spec above and the Done line.
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-HF2-03R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).
