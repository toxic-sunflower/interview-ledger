# Review HF2-04R

- Task: HF2-04R (review of HF2-04, hotfix H-10). Spec: `api.md` 4, BRD section 7. Covers: BR-05.

## Checked
- `Program.cs:48-63`: middleware sits after `UseCors` and `UseExceptionHandler`, before routing and endpoints. It matches only `POST` with path `/api/suspenses//commit` or `/api/suspenses//unwind` (case-insensitive, trailing slash ignored). Everything else goes to `next()`.
- The answer is built with `RequestValidation.ValidateReferenceAsync("")`, the same validator as the normal endpoints. So it is 400 `application/problem+json`, `code` `invalid_request`, `errors.reference`, as the task requires.
- A valid reference (`/api/suspenses/TX-1/commit`) does not match the middleware and reaches routing. Other methods and paths are not affected.
- `git status`: only `Program.cs` is listed in the report. The `Program.cs` diff also contains the Serilog `GetLevel` change (HF2-02) and `ApiOptions.cs` has HF2-01 changes. These do not belong to HF2-04.
- `./verify.sh` → exit 0, 91 passed, 0 failed. Matches the report.
- I did not start PostgreSQL and the API myself, so the runtime behavior of the two 400 answers and the 404 is not reproduced by me.

## Findings
1. `docs/reports/backend/task-HF2-04.md`, medium: AGENTS.md section 3 requires the report to list each check with the command and its output. The report only says "Checked by hand" with a one-line result. There is no command and no output (status, body) for the three requests. The Done line ("the check above is run and its output is in the report") is not met.
2. `Program.cs:51-57`, low: no automated test covers the middleware. The task did not require one, so this is not a blocker.
3. `Program.cs:56-57`, info: `input.Error!` assumes the validator always fails for an empty string. This holds today (empty reference is invalid). If the reference rule changes, this line throws a null reference.

## Verdict
REJECT

Reason: finding 1. The code matches the spec, but the Done line requires the check output in the report and it is missing. Re-run the three requests against the API with PostgreSQL and put the commands and outputs into the report. No code change is needed.
