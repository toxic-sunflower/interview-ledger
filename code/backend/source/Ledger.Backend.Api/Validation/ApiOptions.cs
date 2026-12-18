namespace Ledger.Backend.Api.Validation;

public sealed class ApiOptions
{
    public const string Section = "Api";

    public int MaxReferenceLength { get; set; } = 200;
    public long MaxAmountMinor { get; set; } = 1000000000000;
    public long MaxRequestBodyBytes { get; set; } = 4096;
}
