using System.Text.Json;
using System.Text.Json.Serialization;
using Ledger.Backend.Domain;

namespace Ledger.Backend.Api.Contracts;

public sealed record LedgerResponse(string Currency, long BookedMinor, long ReservedMinor, long AvailableMinor)
{
    public static LedgerResponse From(LedgerSnapshot s) =>
        new(s.Currency, s.BookedMinor, s.ReservedMinor, s.AvailableMinor);
}

public sealed record TransactionResponse(string Reference, long AmountMinor, [property: JsonConverter(typeof(JsonStringEnumConverter))] TransactionStatus Status)
{
    public static TransactionResponse From(Transaction t) => new(t.Reference, t.AmountMinor, t.Status);
}

/// <summary>Creation request as received: raw JSON values, so the validator decides what is acceptable.</summary>
public sealed record CreateSuspenseInput(JsonElement? Reference, JsonElement? AmountMinor);

/// <summary>Validated creation request.</summary>
public sealed record CreateSuspenseRequest(string Reference, long AmountMinor);

/// <summary>Error body (application/problem+json). Used for API documentation only.</summary>
/// <param name="Type">Always <c>about:blank</c>.</param>
/// <param name="Title">Short fixed title of the error.</param>
/// <param name="Status">HTTP status code.</param>
/// <param name="Code">One of: invalid_request (400), not_found (404), reference_conflict, insufficient_funds, final_state_conflict (409), internal_error (500).</param>
/// <param name="TraceId">Request trace id added by ASP.NET Core.</param>
/// <param name="Errors">400 only for field violations: field name to list of messages. Absent for bodies that cannot be parsed.</param>
public sealed record ErrorResponse(string Type, string Title, int Status, string Code, Dictionary<string, string[]>? Errors = null, string? TraceId = null);
