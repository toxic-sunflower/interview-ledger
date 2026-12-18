# Ledger

A single-currency (EUR) ledger with suspense transactions: create, commit, unwind. Backend: ASP.NET Core, PostgreSQL, Dapper. Frontend: Next.js.

## Requirements

Docker with Docker Compose. Nothing else is needed to start the system or run the tests.

## Start

```bash
docker compose up --build -d --wait
```

| Service | URL |
|---------|-----|
| UI | http://localhost:3000 |
| API | http://localhost:8080 |
| Swagger UI | http://localhost:8080/swagger |

The first start creates the schema and a ledger with 100000 minor units (1000.00 EUR). Logs are written to the container output: `docker compose logs api`.

Stop, keeping the data: `docker compose down`. The next `docker compose up -d --wait` shows the same ledger.

## Clean ledger

```bash
docker compose down -v
docker compose up --build -d --wait
```

`-v` removes the database volume; the next start is a clean installation.

## Tests

With Docker only (no .NET SDK on the host):

```bash
docker compose --profile test run --rm tests
```

The exit code is the exit code of `dotnet test`. The TRX report is written to `./TestResults/backend.trx`.

With the .NET SDK on the host:

```bash
./verify.sh
```

It restores, builds and tests the backend (TRX in `./TestResults/backend.trx`), then starts the compose stack and checks it end to end: API smoke, logs, UI, persistence across `down`/`up`, recovery after `docker kill`, clean installation.

SDK version used: .NET 11 (`dotnet --version` 11.0.100-rc.2.26504.105), `LangVersion preview`.

## Amount units

The `Amount` field in the UI is in euros, for example `200.00`. The API takes and returns integer minor units (cents): `amountMinor` 20000 is 200.00 EUR.
