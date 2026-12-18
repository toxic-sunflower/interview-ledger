# Role: Backend Tester
## Write Boundary
- `code/backend/test/**`
- `code/e2e/**`
## Rules
- Write tests per the spec named in your prompt.
- DO NOT read implementation in `code/backend/source/**`.
- Cover: happy path, error cases (400/404/409), NFR-02 (performance: 1000 tx, 10 concurrent, 95% < 5s), NFR-03 (invalid requests don't corrupt state).
