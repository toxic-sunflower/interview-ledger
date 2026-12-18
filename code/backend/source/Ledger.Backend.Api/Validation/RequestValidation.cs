using System.Text.Json;
using FluentValidation;
using FluentValidation.Results;
using Ledger.Backend.Api.Contracts;
using Ledger.Backend.Api.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;

namespace Ledger.Backend.Api.Validation;

/// <summary>Result of validating client input: a valid value, or the 400 response to send.</summary>
public readonly record struct Validated<T>(T? Value, IResult? Error)
{
    public bool IsValid => Error is null;
}

public sealed class RequestValidation(IValidator<CreateSuspenseInput> createValidator, IValidator<string?> referenceValidator, IOptions<ApiOptions> options)
{
    public async Task<Validated<CreateSuspenseRequest>> ReadCreateAsync(HttpRequest request, CancellationToken ct)
    {
        var input = await ParseBodyAsync(request, options.Value.MaxRequestBodyBytes, ct);
        if (input is null) return new(null, ProblemFactory.InvalidBody());

        var result = await createValidator.ValidateAsync(input, ct);
        if (!result.IsValid) return new(null, ProblemFactory.Invalid(Group(result)));

        return new(new CreateSuspenseRequest(input.Reference!.Value.GetString()!, input.AmountMinor!.Value.GetInt64()), null);
    }

    public async Task<Validated<string>> ValidateReferenceAsync(string? reference, CancellationToken ct)
    {
        var result = await referenceValidator.ValidateAsync(reference, ct);
        return result.IsValid
            ? new(reference!, null)
            : new(null, ProblemFactory.Invalid(Group(result)));
    }

    private static async Task<CreateSuspenseInput?> ParseBodyAsync(HttpRequest request, long maxBodyBytes, CancellationToken ct)
    {
        if (!request.HasJsonContentType()) return null;
        var sizeLimit = request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (sizeLimit is { IsReadOnly: false }) sizeLimit.MaxRequestBodySize = maxBodyBytes;
        try
        {
            using var doc = await JsonDocument.ParseAsync(request.Body, cancellationToken: ct);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return null;
            return new CreateSuspenseInput(Field(doc.RootElement, "reference"), Field(doc.RootElement, "amountMinor"));
        }
        catch (JsonException)
        {
            return null;
        }
        catch (BadHttpRequestException)
        {
            return null;
        }
    }

    private static JsonElement? Field(JsonElement obj, string name)
    {
        JsonElement? found = null;
        foreach (var p in obj.EnumerateObject())
            if (p.Name == name) found = p.Value.Clone();
        return found is { ValueKind: JsonValueKind.Null } ? null : found;
    }

    private static Dictionary<string, string[]> Group(ValidationResult result) =>
        result.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
}
