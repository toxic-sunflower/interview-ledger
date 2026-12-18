# AGENTS.md

## 0. Global Rules
- Source of truth: `docs/specs/`. Read only the slice named in your prompt.
- Ambiguity: If prompt misses role/spec/IDs, or spec is unclear: STOP and report `AMBIGUITY`.
- Integrity: Never modify tests to pass. Money = integer minor units (cents). No floats.
- Workflow: Plan (3 bullets in report) → Code → Tests → `./verify.sh`. If blocked, report `BLOCKED`.
- Git: Workers NEVER commit. Supervisor commits after acceptance. Merge changes only through a pull request unless explicitly instructed otherwise.
- Files: Write only in your boundary + 1 report file. No scratch files.
- Language: everything written in the repository is English: specs, tasks, prompts, reports, reviews, code comments, commit messages.

## 1. Roles
Read ONLY your assigned file in `agents/`:
- Backend Dev → `agents/DEVELOPER_BACKEND.md`
- Frontend Dev → `agents/DEVELOPER_FRONTEND.md`
- Integration Dev → `agents/DEVELOPER_INTEGRATION.md`
- Backend Tester → `agents/TESTER_BACKEND.md`
- Frontend Tester → `agents/TESTER_FRONTEND.md`
- Backend Reviewer → `agents/REVIEWER_BACKEND.md`
- Frontend Reviewer → `agents/REVIEWER_FRONTEND.md`
- Integration Reviewer → `agents/REVIEWER_INTEGRATION.md`

## 2. Report Format
Write to `docs/reports/<component>/task-<ID>.md`:
- Task ID + covered BR/NFR IDs
- Files changed
- Command run + exit code
- TRX path (from full `./verify.sh` run)
- Test list (pass/fail)
- Deviations from spec (`none` if none)
- Not done / known gaps
- Proposed commit message (`<TaskID>: <summary>`)
- Handoff notes

Reviewer: Findings (file:line + severity), Verdict (ACCEPT/REJECT), IDs.

## 3. Definition of Done
- Done = Prompt items implemented + tests pass + `./verify.sh` exits 0 + report written.
- Every check named in the task (a `Check:` line) is a command you must run. Start whatever it needs (PostgreSQL in Docker, the API) yourself, then stop it. The report lists each check with the command and its output. A check that was not run means the task is not done: report `BLOCKED` with the reason, never "done, not checked".
- Accepted = `./verify.sh` exits 0 (supervisor run) + Reviewer ACCEPT + `git status` matches report.
- The build never fails. Tester tasks: a red suite on unimplemented behavior is expected (runtime failures only); exit-0 gate applies to Dev tasks.
