# HF2-04 Backend: blank reference segment in the path

Hotfix H-10 from `docs/HOTFIXES.md`. Spec: `api.md` 4 (path validation), BRD section 7.

After this task its review `HF2-04R` follows; the next task starts only after `ACCEPT`.

## HF2-04 Backend: blank reference segment in the path
- Role: Backend Dev. Boundary: `code/backend/source/**`.
- `POST /api/suspenses//commit` and `POST /api/suspenses//unwind` (empty `{reference}` segment, which matches no route) return 400 `application/problem+json` with `code` `invalid_request` and `errors.reference`. The answer is produced before routing (for example by a small middleware); other paths and methods are not affected, and a valid reference still reaches the engine.
- Check: start PostgreSQL in Docker and the API against it; `POST /api/suspenses//commit` and `POST /api/suspenses//unwind` must return 400 with `errors.reference`; `POST /api/suspenses/TX-1/commit` must still return 404.
- Done: the check above is run and its output is in the report; `./verify.sh` exits 0.
- Covers: BR-05, BRD section 7 (400 for a blank reference).

## HF2-04R Backend Reviewer: review of HF2-04
- Role: Backend Reviewer. Read-only.
- Review only the work of HF2-04: its items in this file, its report `docs/reports/*/task-HF2-04.md` and the files it changed. Check against the spec above and the Done line.
- Run `./verify.sh` and compare with the report.
- Report: `docs/reports/review/task-HF2-04R.md`: findings (file:line + severity), verdict (ACCEPT/REJECT).
