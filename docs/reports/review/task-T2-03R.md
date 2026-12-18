# Review T2-03: backend test stage (whole stage)

Reviewed: `docs/specs/testing.md` sections 4 and 5, `docs/reports/backend/task-T2-01.md`, `task-T2-02.md`, `code/backend/test/Ledger.Backend.Tests/Api/*`.
Covers: BR-01..10, NFR-02, NFR-03.

## Commands
- `./verify.sh` -> exit 1 at step `D4. UI smoke` (`UI does not contain 'Booked balance'`). Step 3 (`dotnet test`) is green. Cause of the exit: the frontend, not the backend tests.
- `TestResults/backend.trx`: total 188, executed 188, passed 188, failed 0, not executed 0.
- Load line from the trx: `Load: requests=1740 total=3.39s rps=513.6 p50=9.7ms p95=47.9ms max=158.7ms`.
- `LEDGER_API_URL` mode: not run.

## Coverage of spec section 4 and 5
Every case of 4.1, 4.2, 4.3, 4.4 and 5 has a test with an exact status, `code` and value assertion. Mapping:
- 4.1: `EndpointTests.cs` (initial object compared as an exact string, 201/200/409 on create, replay of Committed and Unwound, list, commit/unwind 200/404/409, BRD example with exact numbers, status strings).
- 4.2: `ValidationTests.cs` (all listed reference and amount values, body cases, content types, path cases including `//`, limit 200/201, body limit, aborted body, ledger unchanged after invalid requests). 409 for 150000 and 999999999 is in `EndpointTests.cs` (`Amount_above_available_is_409_insufficient_funds_and_creates_nothing`).
- 4.3: `ApiConcurrencyTests.cs` (20 same reference; 20 different references 10 x 201 + 10 x 409, ledger `100000/100000/0`; 10+10 commit/unwind; 20 commits; consistency after each).
- 4.4: `RobustnessTests.cs` (leak check with the forbidden list, 404, 405, CORS on 400/404/409/500, preflight, health 200, health not logged, restart durability, database outage and recovery).
- 5: `LoadTests.cs` (1000 creates, 10 workers, every create 201, reads, commits and unwinds, no 5xx, p95 < 5 s, total < 120 s, final state, figures written to the output).

## Weakening check
- No test is skipped, none is excluded by a filter. `SeedOnly*` tests are skipped only under `LEDGER_API_URL`.
- The 17 tests red after T2-01 are green after HFB-01, which changed only `code/backend/source/**` (`git status`: the test project changes are the csproj and the new `Api/` folder). `Api/` is untracked, so no git diff proves the test bodies are unchanged since T2-01; the assertions in the files match the spec and the red list in the T2-01 report (status, `code`, `errors` absent/present).
- No assertion is a bare "not 5xx" where the spec names a status. The only such assertion is `Mixed_parallel_operations_keep_balances_consistent`, an extra test not required by the spec; it also calls `AssertConsistentAsync`.

## Findings
1. `RobustnessTests.cs:104` Low. `Health_is_not_written_to_the_request_log_but_api_requests_are` is `SeedOnlyFact`. Spec 4.4 allows skipping under `LEDGER_API_URL` only for durability and the 500 path. The test captures `Console.Out` of an in-process host, so it cannot run against an external URL. Under compose the "health not logged" case is checked only by `verify.sh` step D3 (not reviewed here).
2. `LoadTests.cs:76` Low. The final state filters by the run prefix and asserts 1000. Spec 5: "`GET /api/suspenses` returns 1000 transactions". On the seeded database the full list is also 1000, but the test does not assert it. Not wrong under `LEDGER_API_URL`, where other rows may exist.
3. `ValidationTests.cs` (`Aborted_body_is_400_never_500`, external branch) Low. The `LEDGER_API_URL` branch checks the status line 400 and `code`, not `application/problem+json`. The in-process branch checks it.
4. `RobustnessTests.cs:39` Info. Unknown route and 405 tests check the status only. Spec 4.4 asks for the status only.
5. Info. The `LEDGER_API_URL` mode of all tests was never run (T2-01 and T2-02 reports list it as a gap).

No Critical, High or Medium findings.

## Verdict
ACCEPT. Section 4 and 5 are covered with specific assertions, the suite is 188/188 green, the tests are not weakened. The `./verify.sh` exit 1 comes from step D4 (frontend), outside this stage.

IDs: BR-01..10, NFR-02, NFR-03.
