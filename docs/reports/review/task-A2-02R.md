# Review A2-02R: endpoints and startup

- Reviewed: A2-02 (spec api.md sections 2, 3, 5, 10), report `docs/reports/backend/task-A2-02.md`, file `Ledger.Backend.Api/Program.cs` (and the A2-01 pieces it calls).
- IDs: BR-01..04, BR-07, BR-08.

## Command run
- `./verify.sh` → exit 0. Tests: 91 total, 91 passed, 0 failed. TRX: `TestResults/backend.trx`. Matches the report.
- Live run against PostgreSQL: attempted by the reviewer (temporary container), did not complete (the command was interrupted). Endpoints are verified by reading the code only; the report also states they were not run live.

## Findings
- F1 (low) `docs/reports/backend/task-A2-02.md:19`: "Tests" gives only a count, AGENTS.md section 2 asks for a test list (pass/fail). No code impact.
- F2 (low) `Program.cs:33-34`: `UseExceptionHandler` is placed before `UseCors`. The exception handler clears the response before writing the 500 body, so CORS headers may be absent on 500 responses and the browser may not read the error body. Not covered by the spec; unconfirmed without a live run. Fix if confirmed: register CORS headers in the handler or reorder and test in stage 2.5.
- F3 (info) `Program.cs:13-14`: `ConnectionStrings:Ledger` has no default in `appsettings.json`; startup throws if it is not set. Spec 10 requires configuration only; the report discloses it. Deployment (stage 3) must pass it.

## Checked, compliant
- Endpoints (spec 3): `GET /api/ledger`, `GET /api/suspenses`, `POST /api/suspenses`, `POST /api/suspenses/{reference}/commit`, `POST .../unwind` call `GetLedgerAsync`, `ListTransactionsAsync`, `SuspenseAsync`, `CommitAsync`, `UnwindAsync` with `Ledger:Id` (default 1) and the request `CancellationToken`.
- Validation runs before the engine call on POST endpoints; on failure the engine is not called (`Program.cs:51,59,66`).
- Result is mapped through `ResultMapper` after the engine call returns (durability, spec 2).
- DI (spec 10): `NpgsqlDataSource` from `ConnectionStrings:Ledger` and `ILedgerEngine` → `LedgerEngine` as singletons; `ILogger` is resolved by the container.
- Migrations: `LedgerMigrator.Migrate(connectionString)` at `Program.cs:31`, after `Build` and before `Run`, so before listening; an exception stops the application with an error.
- `/health` returns 200 with no body (`Program.cs:36`).
- CORS: origins from `Api:AllowedOrigins` (array or comma string), default `http://localhost:3000`, any method and header.
- Port 8080 by default; skipped when `urls` or `http_ports` is configured, so tests and deployment can override.
- `public partial class Program;` present (`Program.cs:72`); all settings are read from configuration.
- No business logic in `Program.cs`.
- Scope: Swagger and Serilog are A2-03 and A2-04; their absence is not a finding.

## Verdict
ACCEPT
