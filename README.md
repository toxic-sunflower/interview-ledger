# Ledger

## Overview

A single-currency (EUR) ledger with suspense transactions: create, commit, unwind. Stack: ASP.NET Core, PostgreSQL, Dapper, Next.js.

## Requirements

Docker with Compose. Nothing else.

## Start

```bash
docker compose up --build -d --wait
```

| Service | URL |
|---------|-----|
| UI | http://localhost:3000 |
| API | http://localhost:8080 |
| Swagger UI | http://localhost:8080/swagger |

Logs: `docker compose logs api`.

`docker compose down` stops the stack and keeps the data.

## Clean ledger

```bash
docker compose down -v
docker compose up --build -d --wait
```

The ledger starts at 100000 minor units (1000.00 EUR).

## Tests

Docker only:

```bash
docker compose --profile test run --rm tests
```

The exit code is the exit code of `dotnet test`. TRX: `./TestResults/backend.trx`.

With the .NET SDK on the host:

```bash
./verify.sh
```

It runs the backend build and tests, the compose stack, API smoke, logs, UI, persistence, recovery after a hard stop, clean install. TRX: `./TestResults/backend.trx`.

Frontend tests (no browser, no containers): `npm test` in `code/frontend/`.

SDK version: .NET 11 (`dotnet --version` of the build), `LangVersion preview`.

## Amount units

The `Amount` field in the UI is in euros (`200.00`). The API takes and returns integer minor units (`amountMinor` 20000 is 200.00 EUR).

## Design decisions

- One PostgreSQL transaction per operation; no other concurrency mechanism.
- Concurrent operations are serialized on the ledger state row. Invariants (`booked >= 0`, `reserved >= 0`, `reserved <= booked`) are enforced by database CHECK constraints and conditional updates, and duplicated in the engine.
- `reference` is the idempotency key: a replay of a successful create, commit or unwind has no further financial effect; the same reference with a different amount is rejected with 409.
- Every successful operation writes a journal row in the same transaction.
- `Available` is never stored; it is `Booked - Reserved`.
- Money is `long` minor units; no floats.
- The engine returns business outcomes as union results, not exceptions; exceptions mean infrastructure failures (500).
- The schema and the initial ledger are created by migrations when the API starts.
- Dapper with SQL kept in constants; manual transaction management.
- API: Minimal API, typed request and error models, FluentValidation, `application/problem+json` errors without internal details, Swagger.
- Logs go to the container output (Serilog), one entry per operation with the outcome.
- Restart policy `unless-stopped`; the API waits for a healthy database.

## Known limitations

- One ledger, one currency (EUR); no authentication, partial operations, fees, FX or incoming funds (BRD section 3).
- API limits: body up to 4096 bytes, `reference` up to 200 characters, `amountMinor` up to 10^12.
- The database password is a local, public value (`ledger`); the database port is not published to the host.
- The `tests` service runs as root, so `TestResults`, `bin` and `obj` created by it in the repository are owned by root.
- Frontend and API are served over plain HTTP on localhost; CORS allows `http://localhost:3000` only.
