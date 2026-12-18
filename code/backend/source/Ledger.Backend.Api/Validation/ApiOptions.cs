namespace Ledger.Backend.Api.Validation;

public sealed class ApiOptions
{
    public const string Section = "Api";

    public int MaxReferenceLength { get; set; } = 64;
    public long MaxAmountMinor { get; set; } = 100000;
    public long MaxRequestBodyBytes { get; set; } = 4096;
}
