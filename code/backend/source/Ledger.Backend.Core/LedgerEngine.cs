using Ledger.Backend.Domain;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Ledger.Backend.Core;

public sealed class LedgerEngine : ILedgerEngine
{
    private readonly NpgsqlDataSource _dataSource;
    private readonly ILogger<LedgerEngine> _logger;

    public LedgerEngine(NpgsqlDataSource dataSource, ILogger<LedgerEngine> logger)
    {
        _dataSource = dataSource;
        _logger = logger;
    }

    public Task<SuspenseResult> SuspenseAsync(long ledgerId, string reference, long amountMinor, CancellationToken ct = default)
    {
        GuardReference(reference);
        GuardAmount(amountMinor);
        GuardLedgerId(ledgerId);
        throw new NotImplementedException();
    }

    public Task<CommitResult> CommitAsync(long ledgerId, string reference, CancellationToken ct = default)
    {
        GuardReference(reference);
        GuardLedgerId(ledgerId);
        throw new NotImplementedException();
    }

    public Task<UnwindResult> UnwindAsync(long ledgerId, string reference, CancellationToken ct = default)
    {
        GuardReference(reference);
        GuardLedgerId(ledgerId);
        throw new NotImplementedException();
    }

    public Task<LedgerQueryResult> GetLedgerAsync(long ledgerId, CancellationToken ct = default)
    {
        GuardLedgerId(ledgerId);
        throw new NotImplementedException();
    }

    public Task<TransactionsQueryResult> ListTransactionsAsync(long ledgerId, CancellationToken ct = default)
    {
        GuardLedgerId(ledgerId);
        throw new NotImplementedException();
    }

    private static void GuardReference(string reference)
    {
        ArgumentNullException.ThrowIfNull(reference);
        if (string.IsNullOrWhiteSpace(reference))
        {
            throw new ArgumentException("Reference must not be empty or whitespace.", nameof(reference));
        }
    }

    private static void GuardAmount(long amountMinor) =>
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(amountMinor, 0L);

    private static void GuardLedgerId(long ledgerId) =>
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(ledgerId, 0L);
}
