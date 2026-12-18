# Report: D3-01 Integration: Dockerfiles

## Task ID and covered IDs
- D3-01. Spec `docs/specs/deploy.md` sections 2, 3. BRD 6.

## Plan
- Write `api.Dockerfile` (SDK build, aspnet:11.0 runtime with `curl`) and `frontend.Dockerfile` (Next.js standalone, non-root).
- Add the `<Dockerfile>.dockerignore` files next to them.
- Build both images, check `curl --version` in the API image, run `./verify.sh`.

## Files changed
- `code/deploy/api.Dockerfile`
- `code/deploy/api.Dockerfile.dockerignore`
- `code/deploy/frontend.Dockerfile`
- `code/deploy/frontend.Dockerfile.dockerignore`
- `docs/reports/integration/task-D3-01.md`

## Commands run
| Command | Exit | Output |
|---|---|---|
| `docker build -f code/deploy/api.Dockerfile -t ledger-api-d301 code/backend` | 0 | image built |
| `docker build -f code/deploy/frontend.Dockerfile -t ledger-fe-d301 code/frontend` | 0 | image built |
| `docker run --rm --entrypoint curl ledger-api-d301 --version` | 0 | `curl 8.18.0 (x86_64-pc-linux-gnu) libcurl/8.18.0 ...` |
| `./verify.sh` | 0 | 91 passed, 0 failed |

Test images were removed after the checks.

## TRX path
`./TestResults/backend.trx`

## Tests
Existing suite: 91 passed, 0 failed. No tests added (Dockerfiles only).

## Deviations from spec
none

## Post-review change (LOW finding)
- `api.Dockerfile`: the three `.csproj` files are copied and restored in a separate layer before `COPY . .`; publish uses `--no-restore`.
- Both `.dockerignore` files now use `**/bin`, `**/obj`, `**/TestResults`, `**/node_modules`, `**/.next`: the bare names matched only the context root, so nested host `obj/` overwrote the container restore result (publish failed with NETSDK1064).
- Re-run: API build exit 0, frontend build exit 0, `curl --version` in the API image works.

## Not done / known gaps
- Compose file, healthcheck, `verify.sh` steps: D3-02, D3-03.
- The frontend image was built but not run (compose is D3-02).

## Proposed commit message
`D3-01: API and frontend Dockerfiles`

## Handoff notes
- API image sets `ASPNETCORE_URLS=http://+:8080`; `Program.cs` also defaults to port 8080.
- Frontend build arg `NEXT_PUBLIC_API_URL` defaults to `http://localhost:8080`; compose should pass it explicitly.
- Frontend runs as the non-root user `app` with `HOSTNAME=0.0.0.0`, `PORT=3000`.
