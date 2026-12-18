# Review S5-04R: README and requirements mapping

IDs: S5-04; spec `docs/specs/final.md` sections 4 and 5; BRD section 8. Read-only review. `./verify.sh` and containers were not run (task rule).

## README.md vs spec 4
- Sections 1-8 are present, in the spec order, in English: OK.
- Commands match the spec (`docker compose up --build -d --wait`, `docker compose down -v`, `docker compose --profile test run --rm tests`, `./verify.sh`, `npm test`): OK.
- URL table, logs command, "down keeps the data", 100000 minor units, TRX path `./TestResults/backend.trx`, units note: OK.
- Design decisions (12 bullets) and known limitations (5 bullets) match the spec text.
- Checked against the code: limits 4096 / 200 / 10^12 (`code/backend/source/Ledger.Backend.Api/Validation/ApiOptions.cs:7-9`), seed 100000 (`Migrations.cs:85`), `restart: unless-stopped` and `service_healthy` (`docker-compose.yml:4,18,30,38,48`), `tests` service under profile `test` (`docker-compose.yml:50-51`), CORS origins (`Program.cs:33`): OK.
- README is not modified in the working tree; it is unchanged since commit `8ab00be`. The report states this: OK.

## docs/requirements-mapping.md vs spec 5
- Every BR-01..10, NFR-01..04 and FR-01..05 has a row with implementation and verification: OK.
- Every source, test and frontend file named in the mapping exists (checked with `ls`). The verify steps D1-D7 match the step names in `verify.sh:82-126`; D2 checks named in the mapping (create 201/200 replay, balances after commit, blank reference 400, unknown reference 404) exist at `verify.sh:87-96`.
- `Api/LoadTests.cs`: 1000 transactions, 10 workers, p95 under 5 s (`LoadTests.cs:11-12,72`), `Category=Load` (`LoadTests.cs:8`): OK.
- BR-06 test claim (409 `insufficient_funds`) is backed by `Api/EndpointTests.cs:71-74`. The row also lists `Api/ValidationTests.cs` for it, but that file has no `insufficient_funds` case (its "never 400" tests are about body size, `ValidationTests.cs:208-226`). Wrong reference.
- Gaps section states honestly: frontend tests outside `verify.sh`, no browser end-to-end test, NFR-02 measured locally: OK.

## Findings
1. `docs/requirements-mapping.md:22` (low): BR-06 verification lists `Api/ValidationTests.cs` as evidence for 409 `insufficient_funds`; that file does not test it. Remove it from the row, or cite `Api/ApiConcurrencyTests.cs`.
2. `docs/reports/integration/task-S5-04.md` "Commands run" (medium): the plan says "check every path named in the mapping exists", but no command is recorded. The README commands were not run (spec 4: "every command in the README is considered run and working"). Both are stated as gaps in the report, so it is honest, but the spec requirement is unverified by the author.
3. `docs/requirements-mapping.md:10,50` (low, outside S5-04): the mapping says the frontend tests use jsdom and name `test/page.test.tsx` (`// @vitest-environment jsdom` at `code/frontend/test/page.test.tsx:1`). Spec 3 sets environment `node` and lists only money, API client and FR-05 error messages. The mapping is accurate to the code; the deviation belongs to S5-02 and S5-02R.
4. `docs/requirements-mapping.md:41-44` (low): FR-01, FR-03 and FR-04 are verified only by `test/page.test.tsx`; the "no local storage" claim at line 45 was not confirmed by a test. `grep` finds no `localStorage` or `sessionStorage` in `code/frontend/src`, so the claim is true.

## Verdict
ACCEPT. The README matches spec 4 and the mapping matches spec 5. Finding 1 is a one-word correction; fix it before the commit. Findings 3 and 4 are for the S5-05 whole-stage review.
