# Report T2-02: load test

Covers: NFR-02 (spec `docs/specs/testing.md` section 5).

## Plan
- Add one xUnit test with trait `Category=Load` on the existing API fixture (`Api/ApiSupport.cs`).
- 10 workers create 1000 transactions (`amountMinor` 1), mixing reads, commits and unwinds; record every request duration.
- Assert no 5xx, p95 < 5 s, total < 120 s, final state; print p50, p95, max, rps.

## Files changed
- `code/backend/test/Ledger.Backend.Tests/Api/LoadTests.cs` (new)

## Commands
- `dotnet test code/backend/Ledger.Backend.slnx --filter "Category=Load"` -> exit 0, 1 passed.
- `docker compose up --build -d --wait`, then `LEDGER_API_URL=http://localhost:8080 dotnet test ... --filter "Category=Load"` -> exit 0, 1 passed; `Load: requests=1740 total=6.19s rps=281.1 p50=17.8ms p95=95.9ms max=294.2ms`; stack stopped with `docker compose down` (exit 0).
- `./verify.sh` -> exit 1 at step `D4. UI smoke` (`UI does not contain 'Booked balance'`). Step 3 (`dotnet test`) is green: 188 passed, 0 failed, 0 skipped. The D4 failure is outside this task (frontend not implemented).

## TRX
`TestResults/backend.trx`

## Tests
- `Api.LoadTests.Thousand_transactions_with_ten_workers_meet_the_performance_targets`: pass.
- Figures from the run: `requests=1740 total=3.44s rps=505.8 p50=10.6ms p95=50.2ms max=157.2ms`; per operation p95: create 53.0 ms, commit 48.3 ms, unwind 52.8 ms, ledger 5.2 ms, list 10.6 ms.

## What the test does
- Worker `w` handles references `i = w, w+10, ...` below 1000; every create must return 201.
- `GET /api/ledger` on every 5th and `GET /api/suspenses` on every 25th index; commit for `i % 10 < 3`, unwind for `i % 10` in 3..4.
- Assertions: no 5xx; every commit, unwind and read returns 200; p95 < 5 s; total < 120 s; the list holds 1000 distinct references with this run's prefix; counts of Committed, Unwound and Suspense equal the counts of successful operations; booked delta = -committed, reserved delta = 1000 - committed - unwound (all amounts are 1); `AssertConsistentAsync`.
- Works with `LEDGER_API_URL` too (unique prefix, deltas); run in that mode against the compose stack, passed.

## Deviations from spec
none

## Not done / known gaps
- none for the test itself.
- `./verify.sh` does not exit 0 because of step D4: the running UI (`localhost:3000`) contains `Ledger` but not `Booked balance`; the frontend (stage 4) is not finished. Per AGENTS.md section 3 the exit-0 gate applies to Dev tasks, not Tester tasks.

## Proposed commit message
`T2-02: load test (NFR-02)`

## Handoff notes
Reviewer T2-02R: run `dotnet test --filter "Category=Load"` and read the `Load:` line in the test output.
