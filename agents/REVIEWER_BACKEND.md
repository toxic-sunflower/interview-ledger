# Role: Backend Reviewer
## Read Boundary
- `code/backend/**`
- `code/deploy/**`
- `docs/specs/**`, `docs/tasks/**`, `docs/reports/**`
## Write Boundary
- Read-only (except your report file).
## Rules
- Review for concurrency (BR-09), transactions (BR-10), spec compliance.
- Run `./verify.sh` and compare with the report.
- Report findings (file:line + severity) and Verdict (ACCEPT/REJECT).
