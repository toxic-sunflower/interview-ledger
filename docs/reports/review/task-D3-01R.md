# Review: D3-01 Dockerfiles

## Scope
- Task D3-01R (`docs/tasks/03-deploy.md`), spec `docs/specs/deploy.md` sections 2 and 3.
- Reviewed: `code/deploy/api.Dockerfile`, `code/deploy/frontend.Dockerfile`, both `.dockerignore` files, report `docs/reports/integration/task-D3-01.md`.

## Checks run
| Command | Exit | Result |
|---|---|---|
| `docker build -f code/deploy/api.Dockerfile code/backend` | 0 | image built |
| `docker build -f code/deploy/frontend.Dockerfile code/frontend` | 0 | image built |
| `docker run --rm --entrypoint curl <api image> --version` | 0 | `curl 8.18.0 ...` |
| `docker run --rm --entrypoint sh <frontend image> -c 'id; ls'` | 0 | `uid=100(app)`; `server.js` present (standalone output) |
| `./verify.sh` | 0 | 91 passed, 0 failed; TRX path printed last |

Test images were removed after the checks. `git status` matches the report (`code/deploy/`, the report file).

## Spec compliance
- Layout (spec 2): Dockerfiles in `code/deploy/`, contexts `code/backend` and `code/frontend`, ignore files named `<Dockerfile>.dockerignore` and containing `bin`, `obj`, `TestResults`, `node_modules`, `.next`. OK.
- API (spec 3): multi-stage; SDK build, `aspnet:11.0` runtime; `curl` installed with `--no-install-recommends` and apt lists removed; `ASPNETCORE_URLS=http://+:8080`; port 8080. OK.
- Frontend (spec 3): multi-stage; standalone output (`next.config.ts` has `output: "standalone"`); non-root user; `NEXT_PUBLIC_API_URL` build argument, default `http://localhost:8080`, set as ENV before the build; port 3000. OK.
- Report matches the commands and results above. Deviations: none.

## Findings
- `code/deploy/api.Dockerfile:3` — LOW — `COPY . .` copies the whole context before `dotnet publish` and there is no separate restore layer, so any source change invalidates the NuGet restore cache. Not required by the spec; no action needed.
- `code/deploy/frontend.Dockerfile:1-27` — INFO — the frontend container was built but not started (stated in the report); the run check belongs to D3-02.

No HIGH or MEDIUM findings.

## Verdict
ACCEPT. IDs: D3-01, spec 2, spec 3, BRD 6.
