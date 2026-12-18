using Ledger.Backend.Domain;

namespace Ledger.Backend.Core;

public interface ILedgerEngine
{
    Task<SuspenseResult> SuspenseAsync(long ledgerId, string reference, long amountMinor, CancellationToken ct = default);
    Task<CommitResult> CommitAsync(long ledgerId, string reference, CancellationToken ct = default);
    Task<UnwindResult> UnwindAsync(long ledgerId, string reference, CancellationToken ct = default);
    Task<LedgerQueryResult> GetLedgerAsync(long ledgerId, CancellationToken ct = default);
    Task<TransactionsQueryResult> ListTransactionsAsync(long ledgerId, CancellationToken ct = default);
}
