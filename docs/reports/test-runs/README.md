# Test runs

Intermediate results of `./verify.sh` (restore, build, test). The final report is written in stage 5 (`docs/tasks/05-final.md`).

| Run | State | Command | Exit | Passed | Failed | TRX |
|-----|-------|---------|------|--------|--------|-----|
| stage1-e1-04 | After E1-04 (engine implemented) | `./verify.sh` | 0 | 87 | 0 | `stage1-e1-04.trx` |

Earlier state (reviewer E1-01R, before E1-04): 81 tests, 19 passed, 62 failed (engine not implemented).
| stage1-review-fixes | After the fixes of the stage 1 review findings | `./verify.sh` | 0 | 91 | 0 | `stage1-review-fixes.trx` |
