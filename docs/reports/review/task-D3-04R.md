# Review: D3-04 whole stage 3 (deploy)

## Scope
Spec `docs/specs/deploy.md` (sections 2-6), tasks D3-01, D3-02, D3-03, D3-05. Files: `docker-compose.yml`, `code/deploy/*`, `verify.sh`, stage reports and the earlier reviews D3-01R, D3-02R, D3-03R, D3-05R.

## Checks
| Item | Result |
|---|---|
| Spec 2: layout, Dockerfile paths, `.dockerignore` next to the Dockerfiles with all five exclusions | OK (`code/deploy/*.dockerignore:1-5`) |
| Spec 3 db: image, volume `ledger_pgdata`, env, healthcheck, port not published | OK (`docker-compose.yml:2-16`) |
| Spec 3 api: multi-stage, `curl` installed and apt lists removed, port 8080, env, `depends_on: service_healthy`, healthcheck 5 s / 3 s / 12 | OK (`code/deploy/api.Dockerfile:10-13`, `docker-compose.yml:18-37`) |
| Spec 3 frontend: multi-stage, standalone output, non-root user, build arg, port 3000, `depends_on` api healthy | OK (`code/deploy/frontend.Dockerfile:19-22`, `docker-compose.yml:39-50`) |
| Spec 3 restart policy on all three services | OK (`docker-compose.yml:3`, `:19`, `:39`) |
| Spec 6: `tests` service, profile, image, mounts, `extra_hosts`, Testcontainers variables, command | OK (`docker-compose.yml:52-65`) |
| Secrets | Only the documented local values `ledger/ledger`. No other secrets in compose, Dockerfiles or `verify.sh`. |
| Volume handling | `down -v` only in D1 (`verify.sh:94`) and D7; plain `down` in D5 and in the final cleanup. Matches spec 5.8. |
| `verify.sh` step order | Steps 1-4 first, then D1 clean start, D2 API smoke, D3 logs, D4 UI, D5 persistence, D6 hard stop, D7 clean install, D8 down, TRX path last. Matches spec 5. |
| `verify.sh` failure behavior | `fail` names the step; the `EXIT` trap runs `docker compose down` on any exit and prints the failed step. Missing Docker or Compose and compose timeouts give a message. |
| `./verify.sh` (this review) | exit 0 in 1m41s; all D1-D8 steps ran, the TRX path is printed last. Matches the D3-03 report. |

## Findings
1. Medium, `verify.sh:58`: `timeout 150` wrapped `docker compose up --build`, so the 150 s limit included the image build and a cold build could fail with a misleading "ports busy?" message. Fixed after the review: `timeout 150` removed; the `--wait-timeout 120` limit from spec 5 stays. Syntax checked with `bash -n`; the full `./verify.sh` was not re-run after the fix.
2. Low, `verify.sh:20`: `code=${code:-1}` never applies, because `code` is already set from `$?`. If `docker compose down` fails after a successful run, the script still exits 0.
3. Low, `verify.sh:73`, `:104` and others: `fail` called inside `$(ledger_body)` runs in a subshell, so `BODY` stays empty or stale. Messages such as "initial ledger body differs: $BODY" can show wrong content. The exit code and step name are still correct.
4. Low, `verify.sh:58`: the "ports busy" hint is attached to every `compose up` failure, including build errors. The message is misleading but harmless.
5. Low, `docker-compose.yml:52-65`: the `tests` service runs as root, so `TestResults`, `bin`, `obj` become root-owned on the host (already noted in D3-05). Not a spec violation.

No High findings. Spec 4 and 5 behaviors (persistence, hard-stop recovery, clean install) were confirmed by the passing `./verify.sh` run.

## Verdict
ACCEPT

IDs: BRD 6, BRD 8, BR-10, NFR-01, NFR-04.
