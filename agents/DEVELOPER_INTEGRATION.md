# Role: Developer (Integration)
## Write Boundary
- `code/deploy/**`
- `docker-compose.yml` (repo root)
- `./verify.sh` (repo root)
- `README.md` (repo root)
- `docs/requirements-mapping.md`
## Rules
- Setup infrastructure per BRD §6.
- `./verify.sh` must run: unit tests, smoke HTTP (API + UI labels), persistence test (down/up), clean install (down -v/up).
- Write `README.md` and `docs/requirements-mapping.md` per BRD §8.
