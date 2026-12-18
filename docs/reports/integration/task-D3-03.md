# Report D3-03

## Task ID and requirements
D3-03 (`docs/tasks/03-deploy.md`). Spec `docs/specs/deploy.md` section 5, steps 1-8. BR-10, NFR-01, NFR-04, BRD 8.

Plan:
- Add deploy steps D1-D7 after the existing backend steps; D8 (`docker compose down`) runs from an `EXIT` trap, also on failure.
- Every failing check calls `fail`, which names the step and exits 1.
- Print the TRX path last (after D8).

## Files changed
- `verify.sh`
- `docs/reports/integration/task-D3-03.md`

## Commands run
- `./verify.sh` -> exit 0 (all backend steps, D1-D8, TRX path printed last).
- Deliberate break: a copy of `verify.sh` with `docker compose down` inserted at the start of step D3, run with `bash` -> exit 1. Output:
  `verify.sh: FAILED at step 'D3. Logs': no log entry with reference=verify-1797603136-295281 and outcome=Created`
  `verify.sh: FAILED at step 'D3. Logs' (exit 1)`
  No containers were left running afterwards (`docker ps -a` empty). The copy was removed.

## TRX path
`/home/serafim/projects/interviews/ledger/TestResults/backend.trx`

## Tests (pass/fail)
Backend suite via `./verify.sh`: pass. Deploy steps D1-D8: pass.

## Deviations from spec
- Step labels are `D1`-`D7`, `D8` to separate them from the backend steps 1-4.
- `UI_EXPECTED` is a bash array (`("Ledger")`) at the top of `verify.sh`.

## Not done / known gaps
- Step 6 checks `Committed` with a regex over the whitespace-stripped JSON list; it assumes `reference` precedes `status` in each item.
- The frontend has no healthcheck, so `--wait` returns when it is running (D3-02R finding 3).
- `restart: unless-stopped` is not yet in compose (D3-05); step 6 passes because `up --wait` recreates the killed containers.

## Proposed commit message
`D3-03: extend verify.sh with deploy steps`

## Handoff notes
Final stage replaces `UI_EXPECTED` with the six labels from spec 5.4.
