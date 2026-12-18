# HF2-02 Backend: no request log for /health

Hotfix H-03 from `docs/HOTFIXES.md`. Spec: `api.md` 10 (health), 9 (logging), NFR-04.

After this task its review `HF2-02R` follows; the next task starts only after `ACCEPT`.

## HF2-02 Backend: no request log for /health
- Role: Backend Dev. Boundary: `code/backend/source/**`.
- Requests to `/health` are not written to the request log (exclude the path in the Serilog request logging setup). Other requests are still logged.
- Check: start PostgreSQL in Docker and the API against it; call `GET /health` and `GET /api/ledger`; the console must show an entry for `GET /api/ledger` and none for `GET /health`.
- Done: the check above is run and its output is in the report; `./verify.sh` exits 0.
- Covers: NFR-04.

## HF2-02R Backend Reviewer: review of HF2-02
- Role: Backend Reviewer. Read-only.
- Review only the work of HF2-02: its items in this file, its report `docs/reports/*/task-HF2-02.md` and the files it changed. Check against the spec above and the Done line.
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-HF2-02R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).
