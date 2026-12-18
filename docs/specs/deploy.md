# Deploy Specification

Stage 3. Scope: Docker images, Docker Compose, extension of `./verify.sh`. Inputs: `docs/specs/api.md`, `docs/specs/frontend.md` (stub), `docs/specs/verify.md`.
Source: `docs/CBS_Ledger_Interview_Candidate_BRD_v1_7.docx`, section 6 and section 8.
README and requirements mapping are written at the final stage, not here.

## 1. Traceability

| ID | Section |
|----|---------|
| BRD 6 (compose, ports, clean install, restart) | 2, 3, 4, 5 |
| BR-10 (persistence across container recreation) | 3, 5.5 |
| NFR-04 (logs in container output) | 3, 5.3 |
| NFR-01 (recovery after a hard stop) | 3, 5.6 |
| BRD 8 (repeatable test command, TRX) | 5, 6 |

## 2. Layout

- `docker-compose.yml` at the repository root.
- Dockerfiles: `code/deploy/api.Dockerfile` and `code/deploy/frontend.Dockerfile`. Build contexts are `code/backend` and `code/frontend`. Docker ignore rules live next to the Dockerfiles as `api.Dockerfile.dockerignore` and `frontend.Dockerfile.dockerignore` (excluding `bin`, `obj`, `TestResults`, `node_modules`, `.next`).
- Command from the repository root: `docker compose up --build -d`.

## 3. Services

### Restart policy
- All three services use `restart: unless-stopped`, so an API or database that crashes or is killed starts again (NFR-01). A restarted API waits for a healthy database (`depends_on` is evaluated only at `up`; the API exits on a failed connection and is restarted by the policy until the database accepts connections).

### db
- Image `postgres:17-alpine`.
- Named volume `ledger_pgdata` mounted at `/var/lib/postgresql/data`.
- Environment: `POSTGRES_DB=ledger`, `POSTGRES_USER=ledger`, `POSTGRES_PASSWORD=ledger`. These are local, non-secret values written in the compose file (the BRD forbids private credentials).
- Healthcheck: `pg_isready -U ledger -d ledger`.
- Port is not published to the host.

### api
- Built from `code/deploy/api.Dockerfile` (multi-stage: SDK build, ASP.NET runtime image `mcr.microsoft.com/dotnet/aspnet:11.0`). The runtime stage installs `curl` (`apt-get update && apt-get install -y --no-install-recommends curl`, then the apt lists are removed), because the base image has no HTTP client.
- Published port `8080:8080`. The application listens on `http://+:8080`.
- Environment: `ConnectionStrings__Ledger=Host=db;Port=5432;Database=ledger;Username=ledger;Password=ledger`, `Ledger__Id=1`, `Api__AllowedOrigins__0=http://localhost:3000`.
- `depends_on` db with `condition: service_healthy`.
- Healthcheck: `curl --fail --silent http://localhost:8080/health`, interval 5 s, timeout 3 s, retries 12.
- Logs go to stdout (NFR-04).

### frontend
- Built from `code/deploy/frontend.Dockerfile` (multi-stage, Next.js standalone output, non-root user).
- Build argument `NEXT_PUBLIC_API_URL=http://localhost:8080`.
- Published port `3000:3000`.
- `depends_on` api with `condition: service_healthy`.

## 4. Behavior

- Clean installation: a fresh volume is migrated and seeded by the API at startup (engine spec 10.3), so the ledger starts at 100000 minor units.
- `docker compose down` followed by `docker compose up -d` keeps the data (the volume stays).
- `docker compose down -v` removes the volume; the next start is a clean installation.
- If the API starts before the database accepts connections, it fails; the `depends_on` condition prevents this.
- The three services are the only ones; no extra infrastructure.

## 5. verify.sh extension

Steps 1-4 of `docs/specs/verify.md` stay unchanged and run first. New steps run after them, in this order (numbers below are deploy step numbers):

1. Clean start: `docker compose down -v`, then `docker compose up --build -d --wait`.
2. API smoke (`curl` only, no other tools), with a unique reference `R1`:
   - `GET http://localhost:8080/api/ledger` returns 200 and the body equals `{"currency":"EUR","bookedMinor":100000,"reservedMinor":0,"availableMinor":100000}` (spaces ignored).
   - `POST /api/suspenses` with `R1` and `amountMinor` 20000 returns 201; the same request again returns 200.
   - `GET /api/suspenses` contains `R1`.
   - `POST /api/suspenses/R1/commit` returns 200 and the ledger shows booked 80000, reserved 0, available 80000.
   - `POST /api/suspenses` with a blank reference returns 400.
   - `POST /api/suspenses/<unknown reference>/commit` returns 404.
3. Logs (NFR-04): `docker compose logs api` contains entries with `reference=R1` and the outcomes `Created`, `Replayed` and `Done`, and an entry with the outcome `NotFound` for the unknown reference (successful and rejected operations).
4. UI smoke: `GET http://localhost:3000/` returns 200 and the HTML contains every string of the variable `UI_EXPECTED` defined at the top of `verify.sh`. At the stub stage the value is `Ledger`; the final stage replaces it with: `Booked balance`, `Reserved balance`, `Available balance`, `Reference`, `Amount`, `Create suspense`.
5. Persistence: read the ledger body; `docker compose down` (no `-v`); `docker compose up -d --wait`; the ledger body is identical and `R1` is still listed.
6. Recovery after a hard stop (NFR-01): read the ledger body; `docker kill` the `db` and `api` containers (SIGKILL); `docker compose up -d --wait`; the ledger body is identical and `R1` is still listed with status `Committed`.
7. Clean install: `docker compose down -v`; `docker compose up -d --wait`; the ledger body equals the initial body of step 2.
8. `docker compose down` at the end (always, also on failure); the volume is removed with `-v` only in steps 1 and 7.

Rules:
- Each step prints its name; the first failing step stops the script with a non-zero exit code.
- The script prints the TRX path (`./TestResults/backend.trx`) last, as before.
- Port conflicts, missing Docker or timeouts produce a clear message. The `--wait` timeout is 120 seconds.

## 6. Tests with Docker only

BRD section 8 says that the evaluation environment provides Docker and Compose only, so the tests must run without a .NET SDK on the host.

- Service `tests` in `docker-compose.yml`, profile `test` (it does not start with `docker compose up`).
- Image `mcr.microsoft.com/dotnet/sdk:11.0`. The repository is mounted at `/src`, the Docker socket at `/var/run/docker.sock` (Testcontainers needs it), `extra_hosts: host.docker.internal:host-gateway`, environment `TESTCONTAINERS_HOST_OVERRIDE=host.docker.internal`, `TESTCONTAINERS_RYUK_DISABLED=false`.
- Command: `docker compose --profile test run --rm tests`. It runs `dotnet test code/backend/Ledger.Backend.slnx --results-directory /src/TestResults --logger "trx;LogFileName=backend.trx"`; the TRX appears in `./TestResults/backend.trx` on the host.
- The command exits with the exit code of `dotnet test`.
- This is the command the README documents for evaluators. `./verify.sh` keeps using the host SDK.

## 7. Open items

None.
