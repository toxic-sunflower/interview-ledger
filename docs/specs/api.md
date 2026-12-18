# API Specification

Stage 2. Scope: HTTP layer over the ledger engine (`docs/specs/ledger_engine.md`, section 10 is the engine contract) and Swagger. Deployment, UI and load tests are out of scope.
Source: `docs/CBS_Ledger_Interview_Candidate_BRD_v1_7.docx`, section 7 (the HTTP/JSON contract is fixed).

## 1. Traceability

| ID | Section |
|----|---------|
| BR-01..04 | 3 (endpoints) |
| BR-05 | 4 |
| BR-06, BR-07 | 5 |
| BR-08 | 3, 5 |
| BR-09, BR-10 | 3 (engine guarantees, result returned after commit) |
| NFR-03 | 4, 6, 7 |
| NFR-04 | 9 |

## 2. Rules

- C# / .NET, project `Ledger.Backend.Api`. Minimal API.
- The API holds no business logic: it validates input, calls `ILedgerEngine`, maps the result to HTTP.
- Money in the API is a JSON integer in cents (`amountMinor`).
- JSON property names are camelCase. Enums are serialized as strings.
- Listens on port 8080.
- The ledger id is taken from configuration (`Ledger:Id`, `long`) and passed to every engine call.
- A successful response is sent only after the engine call has returned (the operation is durable).
- Unknown fields in request bodies are ignored.

## 3. Endpoints

| Method and path | Request | Success |
|---|---|---|
| `GET /api/ledger` | none | 200, ledger object |
| `GET /api/suspenses` | none | 200, array of transaction objects |
| `POST /api/suspenses` | creation object | 201 new, 200 replay; transaction object |
| `POST /api/suspenses/{reference}/commit` | none | 200; transaction object, including replay |
| `POST /api/suspenses/{reference}/unwind` | none | 200; transaction object, including replay |

Objects:
- Ledger: `{"currency":"EUR","bookedMinor":100000,"reservedMinor":0,"availableMinor":100000}`
- Creation: `{"reference":"TX-001","amountMinor":20000}`
- Transaction: `{"reference":"TX-001","amountMinor":20000,"status":"Suspense"}`; `status` is `Suspense`, `Committed` or `Unwound`.

Calls:
- `GET /api/ledger` → `GetLedgerAsync`.
- `GET /api/suspenses` → `ListTransactionsAsync`; array order as returned by the engine.
- `POST /api/suspenses` → `SuspenseAsync`.
- `POST .../commit` → `CommitAsync`; `POST .../unwind` → `UnwindAsync`.

## 4. Input validation

The API validates all client input with FluentValidation before calling the engine. Invalid input returns 400 with the list of invalid fields and messages (section 6), and the engine is not called.

- The request contract of `POST /api/suspenses` is a typed model `{ string Reference, long AmountMinor }` bound by the standard JSON deserializer. FluentValidation validates this model. The API does not parse the body by hand and does not use `JsonElement`.
- Missing body, empty body, malformed JSON, wrong content type: 400 with a generic message (no parser details).
- Body larger than `Api:MaxRequestBodyBytes` (default 4096), or a body that cannot be read (connection aborted, malformed transfer): 400 `invalid_request` with a generic message. Reading errors (`BadHttpRequestException`) are handled where the body is parsed and never become 500.
- Missing field, `null` field: 400, reported for that field.
- `reference`: not null, not empty, not whitespace, length at most `Api:MaxReferenceLength` (default 200).
- `amountMinor`: `long`, greater than zero, at most `Api:MaxAmountMinor` (default 1000000000000, that is 10^12 minor units). The limit only guards against overflow; an amount above the available funds but within the limit is a business rejection (409 `insufficient_funds`), not 400. A value that cannot be deserialized into `long` (a string `"20000"`, a number with a fraction or exponent `200.5`, `2e4`, `true`, an object, an array, a value above `long` range) is a body that cannot be parsed: 400 `invalid_request` with a generic message, `errors` absent (same as malformed JSON). A missing field is the default value of the model and is reported by the validator for that field.
- `{reference}` in the path of commit and unwind: not whitespace, length at most `Api:MaxReferenceLength`. Violation: 400. An empty segment (`/api/suspenses//commit`, `/api/suspenses//unwind`, with `POST`) matches no route, so a small middleware before routing answers it with 400 `invalid_request` and `errors.reference`.
- Each violation produces a message naming the field and the rule (for example `amountMinor must be greater than 0`, `reference must not be empty`).
- Validation is the only place where client input limits are enforced; the engine only has guard clauses (a thrown guard exception is a bug and becomes 500).

## 5. Result mapping

| Engine result | HTTP | Error `code` |
|---|---|---|
| `Created` | 201 | |
| `Replayed`, `Done`, `LedgerSnapshot`, `TransactionList` | 200 | |
| `NotFound` (commit, unwind) | 404 | `not_found` |
| `Conflict(ReferenceReuse)` | 409 | `reference_conflict` |
| `Conflict(InsufficientFunds)` | 409 | `insufficient_funds` |
| `Conflict(FinalState)` | 409 | `final_state_conflict` |
| `LedgerNotFound` | 500 | `internal_error` |
| any exception | 500 | `internal_error` |

`LedgerNotFound` is a server configuration problem, not a client error.

## 6. Error body

Content type `application/problem+json`. The body is the typed model `ErrorResponse` (`Type`, `Title`, `Status`, `Code`, `Errors`, `TraceId`), serialized as the real response of every error. The API does not build error bodies from `ProblemDetails.Extensions` or other untyped bags. The JSON shape is the one below:

```json
{"type":"about:blank","title":"Insufficient funds","status":409,"code":"insufficient_funds"}
```

- `traceId` is present and carries no internal details.
- 400 additionally contains `errors`: an object from field name (`reference`, `amountMinor`) to an array of messages. For a body that cannot be parsed, `errors` is absent.
- `code` is one of: `invalid_request`, `not_found`, `reference_conflict`, `insufficient_funds`, `final_state_conflict`, `internal_error`. 400 always uses `invalid_request`.
- Bodies never contain stack traces, exception messages, SQL, connection strings or parser details (NFR-03). 500 uses the fixed title `Internal error`.
- Unknown routes and unsupported methods use the default 404 and 405 behavior of ASP.NET Core.

## 7. Exception handling

- A global handler turns any unhandled exception (database failure, timeout, guard exception, cancellation not caused by the client) into 500 `internal_error`. Details go to the log only.
- The service stays up after any failed request.
- A failed or invalid request never changes ledger state (engine transactions roll back).

## 8. Swagger

- OpenAPI document at `/swagger/v1/swagger.json`, Swagger UI at `/swagger`. Swashbuckle.AspNetCore.
- All five endpoints are documented with request and response schemas and every status code from sections 3 and 5.
- Examples for the creation object and the error body.
- Swagger is enabled in all environments.

## 9. Logging (NFR-04)

- Serilog writes to the console (container logs). Level from configuration, default `Information`.
- The API logs its own part: one entry per request with method, path, status code and duration (Serilog request logging). Validation failures (400) and error mappings are visible in these entries.
- The engine logs financial outcomes (engine spec 10.4). The API does not repeat them.
- Exceptions caught by the global handler are logged with the exception at `Error` level.

## 10. Configuration and startup

- `ConnectionStrings:Ledger`: PostgreSQL connection string. The API builds `NpgsqlDataSource` from it and registers `ILedgerEngine` (`LedgerEngine`) in DI.
- `Ledger:Id`, `Api:MaxReferenceLength`, `Api:MaxAmountMinor`, `Api:MaxRequestBodyBytes`, Serilog settings.
- `Program` is declared `public partial class Program` so that tests can host the application with `WebApplicationFactory<Program>`. All settings can be overridden by configuration (environment variables, in-memory configuration).
- `GET /health` returns 200 with no body once the application is running. Requests to `/health` are not written to the request log (container log noise).
- CORS: allowed origins from `Api:AllowedOrigins` (default `http://localhost:3000`), any method and header. The CORS middleware runs before the exception handler, so error responses, including 500, carry the CORS headers and the browser can read them.
- At startup, before the application starts listening, the API applies the schema migrations (`LedgerMigrator.Migrate`, engine spec 10.3). If migration fails, the application exits with an error.
- The ledger with its initial balance (`Ledgers` id 1, EUR; `LedgerState` booked 100000, reserved 0) is created by the seed migration (engine spec 10.3). `Ledger:Id` defaults to 1.

## 11. Open items

None.
