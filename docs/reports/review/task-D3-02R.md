# Review: D3-02R (review of D3-02)

IDs: D3-02; spec `docs/specs/deploy.md` sections 2, 3, 4; BRD 6, BR-10, NFR-04.

## Checks run
| Command | Exit | Result |
|---|---|---|
| `./verify.sh` | 0 | 91 passed, 0 failed; matches the report |
| `docker compose config -q` | 0 | valid |
| `docker compose up --build -d --wait` | 0 | db, api, frontend `Healthy` |
| `curl http://localhost:8080/health` | 0 | 200 |
| `curl http://localhost:3000/` | 0 | 200 |
| `docker compose ps` | 0 | api `(healthy)`, db `(healthy)`, db port not published (`5432/tcp` only) |
| `docker compose down -v` | 0 | containers, `ledger_pgdata`, network removed |

## Spec compliance
- db: image, env, named volume at `/var/lib/postgresql/data`, `pg_isready` healthcheck, no published port: match (docker-compose.yml:2-14).
- api: build context `code/backend` with `../deploy/api.Dockerfile`, env values, port 8080:8080, `depends_on` db `service_healthy`, healthcheck curl, 5 s / 3 s / 12: match (docker-compose.yml:16-33).
- frontend: build arg `NEXT_PUBLIC_API_URL`, port 3000:3000, `depends_on` api `service_healthy`: match (docker-compose.yml:35-44).
- Only the three services exist. Secrets: only the documented local values.

## Findings
1. docker-compose.yml:1-44, severity none (by task scope): `restart: unless-stopped` and the `tests` service are absent. Spec section 3 requires them, but task D3-05 owns them and the report records this. Not a defect of D3-02.
2. docker-compose.yml:44, severity info: explicit `name: ledger_pgdata` on the volume. The report lists it as a deviation. It matches the spec volume name and makes it independent of the project directory. Acceptable.
3. docker-compose.yml:35-44, severity info: the frontend has no healthcheck. The spec defines none; `--wait` returns once it runs.

## Verdict
ACCEPT.
