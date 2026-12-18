# Review A2-01R: validation, mapping, errors

- Reviewed: A2-01 (spec api.md sections 2, 4, 5, 6, 7), report `docs/reports/backend/task-A2-01.md`, files in `Ledger.Backend.Api`.
- IDs: BR-05, NFR-03.

## Command run
- `./verify.sh` → exit 0. Tests: 91 total, 91 passed, 0 failed. TRX: `TestResults/backend.trx`.
- Report says "existing 87 tests"; actual run is 91 (see F2).

## Повторная проверка
- `./verify.sh` → exit 0, 91/91.
- F1 исправлен: `Dtos.cs:13` `[property: JsonConverter(typeof(JsonStringEnumConverter))]` на `Status`.
- F2 исправлен: отчёт указывает 91 тест.
- F3 без изменений (действий не требуется).

## Findings (первичная проверка)
- F1 (medium) `Contracts/Dtos.cs:12`: `TransactionResponse.Status` is a `TransactionStatus` enum with no string converter. Nothing in the project configures `JsonStringEnumConverter` (`Program.cs` is the template; no `ConfigureHttpJsonOptions`; `Domain/Types.cs:3` has no converter). `Results.Json` / `Results.Ok` use default web options, so `status` is serialized as a number (`0`), not `"Suspense"`. Violates spec 2 and 3 ("Enums are serialized as strings", `status` is `Suspense`, `Committed` or `Unwound`). The handoff notes of the report do not mention this. Fix: `[JsonConverter(typeof(JsonStringEnumConverter))]` on the property, or `ConfigureHttpJsonOptions` plus passing the options in `Results.Json` in `ResultMapper.cs:11`.
- F2 (low) `docs/reports/backend/task-A2-01.md:21`: report states 87 engine tests; the verify run has 91.
- F3 (low) `Errors/ApiExceptionHandler.cs:14`: if the response has already started, `ExecuteAsync` can throw inside the handler. Not covered by the spec; no action required.

## Checked, compliant
- Validation (spec 4): body must be a JSON object; empty, malformed, wrong content type, non-object → 400 without `errors`; missing/null field reported per field; `amountMinor` accepts only a JSON integer literal fitting `long` (string, fraction, exponent, bool, object, array, overflow → 400), `> 0`, `<= Api:MaxAmountMinor`; `reference` not null/empty/whitespace, `<= Api:MaxReferenceLength`; path reference validator the same; unknown fields ignored; messages name field and rule.
- Mapping (spec 5): all rows present; `LedgerNotFound` → 500 `internal_error`; `Created` → 201; `Replayed`, `Done`, queries → 200.
- Errors (spec 6, NFR-03): `Results.Problem` with `type`, `title`, `status`, `code`; `errors` only for field violations; 500 title `Internal error`; no exception text, parser details or stack traces in bodies.
- Exception handler (spec 7): logs at Error, returns 500 `internal_error`; client-aborted cancellation is not turned into 500.
- No business logic in the API layer. `LangVersion preview` matches the other projects.
- Scope: endpoints, DI and `UseExceptionHandler` are A2-02; absence is not a finding.

## Verdict
ACCEPT (после повторной проверки; F1 и F2 исправлены).
