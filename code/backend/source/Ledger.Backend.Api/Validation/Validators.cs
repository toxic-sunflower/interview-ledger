using System.Text.Json;
using FluentValidation;
using Ledger.Backend.Api.Contracts;
using Microsoft.Extensions.Options;

namespace Ledger.Backend.Api.Validation;

public sealed class CreateSuspenseValidator : AbstractValidator<CreateSuspenseInput>
{
    public CreateSuspenseValidator(IOptions<ApiOptions> options)
    {
        var o = options.Value;

        RuleFor(x => x.Reference).Custom((value, ctx) =>
        {
            var message = value is not { } e
                ? "reference is required"
                : e.ValueKind != JsonValueKind.String
                    ? "reference must be a string"
                    : ReferenceRules.Check(e.GetString(), o.MaxReferenceLength);
            if (message is not null) ctx.AddFailure("reference", message);
        });

        RuleFor(x => x.AmountMinor).Custom((value, ctx) =>
        {
            string? message = null;
            if (value is not { } e) message = "amountMinor is required";
            else if (e.ValueKind != JsonValueKind.Number || !e.TryGetInt64(out var amount))
                message = "amountMinor must be an integer";
            else if (amount <= 0) message = "amountMinor must be greater than 0";
            else if (amount > o.MaxAmountMinor) message = $"amountMinor must be at most {o.MaxAmountMinor}";
            if (message is not null) ctx.AddFailure("amountMinor", message);
        });
    }
}

public sealed class ReferenceValidator : AbstractValidator<string?>
{
    public ReferenceValidator(IOptions<ApiOptions> options)
    {
        var max = options.Value.MaxReferenceLength;
        RuleFor(x => x).Custom((value, ctx) =>
        {
            var message = ReferenceRules.Check(value, max);
            if (message is not null) ctx.AddFailure("reference", message);
        });
    }
}

internal static class ReferenceRules
{
    public static string? Check(string? value, int maxLength) =>
        string.IsNullOrEmpty(value) ? "reference must not be empty"
        : string.IsNullOrWhiteSpace(value) ? "reference must not be whitespace"
        : value.Length > maxLength ? $"reference must be at most {maxLength} characters"
        : null;
}
