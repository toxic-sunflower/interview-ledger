# Role: Integration Reviewer
## Write Boundary
- `code/deploy/**`
- `docker-compose.yml` (repo root)
- `./verify.sh` (repo root)
- `README.md` (repo root)
- `docs/requirements-mapping.md`
## Rules
- Review infrastructure per BRD §6.
- `./verify.sh` must run: unit tests, smoke HTTP (API + UI labels), persistence test (down/up), clean install (down -v/up).
