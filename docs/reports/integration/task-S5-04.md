# Report: S5-04 Integration: README and mapping

## Task ID and requirements
- S5-04 (`docs/tasks/05-final.md`), spec `docs/specs/final.md` sections 4 and 5. Covers BRD 8 (README, mapping); mapping lists BR-01..10, NFR-01..04, FR-01..05.

## Plan
- Compare `README.md` with spec 4 section by section.
- Write `docs/requirements-mapping.md` per spec 5.
- Check every path named in the mapping exists.

## Files changed
- `docs/requirements-mapping.md` (new)
- `README.md`: unchanged, already matches spec 4 (sections, order, commands, limitations).

## Commands run + exit code
- Reading and comparison only. `./verify.sh` not run (documentation task, no code changed).

## TRX path
- Not applicable.

## Test list
- Not applicable.

## Deviations from spec
- none

## Not done / known gaps
- Mapping paths for test classes are at file level; the mapping was not checked test by test against a run.
- Commands in the README were not re-run in this task.

## Proposed commit message
- `S5-04: requirements mapping`

## Handoff notes
- `git status` also shows changes from S5-01 and S5-02 (`page.tsx`, `task-S5-01.md`, frontend tests, `package.json`), not from this task.
