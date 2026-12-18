# Role: Frontend Tester
## Write Boundary
- `code/frontend/test/**`
## Rules
- Write tests per the spec named in your prompt. No browser, no containers.
- DO NOT read implementation in `code/frontend/src/**`.
- Cover: happy path, validation & API error cases (400/404/409/500), UI states (loading, error, empty).
- Cover edge cases: currency/date formatting, double-submit prevention, filter/pagination race conditions, invalid input does not corrupt UI state.
