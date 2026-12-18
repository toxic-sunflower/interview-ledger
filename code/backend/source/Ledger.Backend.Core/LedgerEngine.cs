using Ledger.Backend.Core.Persistence;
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
        return SuspenseCoreAsync(ledgerId, reference, amountMinor, ct);
    }

    public Task<CommitResult> CommitAsync(long ledgerId, string reference, CancellationToken ct = default)
    {
        GuardReference(reference);
        GuardLedgerId(ledgerId);
        return CommitCoreAsync(ledgerId, reference, ct);
    }

    public Task<UnwindResult> UnwindAsync(long ledgerId, string reference, CancellationToken ct = default)
    {
        GuardReference(reference);
        GuardLedgerId(ledgerId);
        return UnwindCoreAsync(ledgerId, reference, ct);
    }

    public async Task<LedgerQueryResult> GetLedgerAsync(long ledgerId, CancellationToken ct = default)
    {
        GuardLedgerId(ledgerId);
        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);

        var row = await LedgerStore.GetSnapshotAsync(connection, transaction, ledgerId, ct);
        await transaction.CommitAsync(ct);

        if (row is null)
        {
            Log("GetLedger", ledgerId, null, null, nameof(LedgerNotFound), LogLevel.Warning);
            return new LedgerNotFound();
        }

        Log("GetLedger", ledgerId, null, null, nameof(LedgerSnapshot), LogLevel.Information);
        return new LedgerSnapshot(row.Currency, row.Booked, row.Reserved, row.Booked - row.Reserved);
    }

    public async Task<TransactionsQueryResult> ListTransactionsAsync(long ledgerId, CancellationToken ct = default)
    {
        GuardLedgerId(ledgerId);
        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct);

        if (!await LedgerStore.LedgerExistsAsync(connection, transaction, ledgerId, ct))
        {
            await transaction.RollbackAsync(ct);
            Log("ListTransactions", ledgerId, null, null, nameof(LedgerNotFound), LogLevel.Warning);
            return new LedgerNotFound();
        }

        var rows = await LedgerStore.ListTransactionsAsync(connection, transaction, ledgerId, ct);
        await transaction.CommitAsync(ct);

        Log("ListTransactions", ledgerId, null, null, nameof(TransactionList), LogLevel.Information);
        return new TransactionList(rows.Select(r => r.ToDomain()).ToList());
    }

    private async Task<SuspenseResult> SuspenseCoreAsync(long ledgerId, string reference, long amount, CancellationToken ct)
    {
        const string op = "Suspense";
        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);

        if (!await LedgerStore.LedgerExistsAsync(connection, transaction, ledgerId, ct))
        {
            await transaction.RollbackAsync(ct);
            Log(op, ledgerId, reference, amount, nameof(LedgerNotFound), LogLevel.Warning);
            return new LedgerNotFound();
        }

        var transactionId = await LedgerStore.InsertTransactionAsync(connection, transaction, ledgerId, reference, amount, ct);
        if (transactionId is null)
        {
            var existing = await LedgerStore.GetTransactionAsync(connection, transaction, ledgerId, reference, ct)
                ?? throw new InvalidOperationException("Transaction row vanished after unique conflict.");
            await transaction.RollbackAsync(ct);

            if (existing.Amount == amount)
            {
                Log(op, ledgerId, reference, amount, nameof(Replayed), LogLevel.Information);
                return new Replayed(existing.ToDomain());
            }

            Log(op, ledgerId, reference, amount, $"Conflict:{ConflictReason.ReferenceReuse}", LogLevel.Warning);
            return new Conflict(ConflictReason.ReferenceReuse);
        }

        var state = await LedgerStore.ReserveFundsAsync(connection, transaction, ledgerId, amount, ct);
        if (state is null)
        {
            if (!await LedgerStore.StateExistsAsync(connection, transaction, ledgerId, ct))
            {
                throw new InvalidOperationException($"LedgerState row of ledger {ledgerId} is missing.");
            }

            await transaction.RollbackAsync(ct);
            Log(op, ledgerId, reference, amount, $"Conflict:{ConflictReason.InsufficientFunds}", LogLevel.Warning);
            return new Conflict(ConflictReason.InsufficientFunds);
        }

        await LedgerStore.InsertJournalAsync(connection, transaction, ledgerId, transactionId.Value, op, amount, state, ct);
        await transaction.CommitAsync(ct);

        Log(op, ledgerId, reference, amount, nameof(Created), LogLevel.Information);
        return new Created(new Transaction(reference, amount, TransactionStatus.Suspense));
    }

    private async Task<CommitResult> CommitCoreAsync(long ledgerId, string reference, CancellationToken ct)
    {
        const string op = "Commit";
        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);

        if (!await LedgerStore.LedgerExistsAsync(connection, transaction, ledgerId, ct))
        {
            await transaction.RollbackAsync(ct);
            Log(op, ledgerId, reference, null, nameof(LedgerNotFound), LogLevel.Warning);
            return new LedgerNotFound();
        }

        var changed = await LedgerStore.CommitTransactionAsync(connection, transaction, ledgerId, reference, ct);
        if (changed is null)
        {
            var existing = await LedgerStore.GetTransactionAsync(connection, transaction, ledgerId, reference, ct);
            await transaction.RollbackAsync(ct);

            if (existing is null)
            {
                Log(op, ledgerId, reference, null, nameof(NotFound), LogLevel.Warning);
                return new NotFound();
            }

            if (existing.ToDomain().Status == TransactionStatus.Committed)
            {
                Log(op, ledgerId, reference, existing.Amount, nameof(Replayed), LogLevel.Information);
                return new Replayed(existing.ToDomain());
            }

            Log(op, ledgerId, reference, existing.Amount, $"Conflict:{ConflictReason.FinalState}", LogLevel.Warning);
            return new Conflict(ConflictReason.FinalState);
        }

        var state = await LedgerStore.SettleCommitAsync(connection, transaction, ledgerId, changed.Amount, ct)
            ?? throw new InvalidOperationException($"LedgerState row of ledger {ledgerId} is missing.");
        await LedgerStore.InsertJournalAsync(connection, transaction, ledgerId, changed.Id, op, changed.Amount, state, ct);
        await transaction.CommitAsync(ct);

        Log(op, ledgerId, reference, changed.Amount, nameof(Done), LogLevel.Information);
        return new Done(new Transaction(reference, changed.Amount, TransactionStatus.Committed));
    }

    private async Task<UnwindResult> UnwindCoreAsync(long ledgerId, string reference, CancellationToken ct)
    {
        const string op = "Unwind";
        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);

        if (!await LedgerStore.LedgerExistsAsync(connection, transaction, ledgerId, ct))
        {
            await transaction.RollbackAsync(ct);
            Log(op, ledgerId, reference, null, nameof(LedgerNotFound), LogLevel.Warning);
            return new LedgerNotFound();
        }

        var changed = await LedgerStore.UnwindTransactionAsync(connection, transaction, ledgerId, reference, ct);
        if (changed is null)
        {
            var existing = await LedgerStore.GetTransactionAsync(connection, transaction, ledgerId, reference, ct);
            await transaction.RollbackAsync(ct);

            if (existing is null)
            {
                Log(op, ledgerId, reference, null, nameof(NotFound), LogLevel.Warning);
                return new NotFound();
            }

            if (existing.ToDomain().Status == TransactionStatus.Unwound)
            {
                Log(op, ledgerId, reference, existing.Amount, nameof(Replayed), LogLevel.Information);
                return new Replayed(existing.ToDomain());
            }

            Log(op, ledgerId, reference, existing.Amount, $"Conflict:{ConflictReason.FinalState}", LogLevel.Warning);
            return new Conflict(ConflictReason.FinalState);
        }

        var state = await LedgerStore.ReleaseReserveAsync(connection, transaction, ledgerId, changed.Amount, ct)
            ?? throw new InvalidOperationException($"LedgerState row of ledger {ledgerId} is missing.");
        await LedgerStore.InsertJournalAsync(connection, transaction, ledgerId, changed.Id, op, changed.Amount, state, ct);
        await transaction.CommitAsync(ct);

        Log(op, ledgerId, reference, changed.Amount, nameof(Done), LogLevel.Information);
        return new Done(new Transaction(reference, changed.Amount, TransactionStatus.Unwound));
    }

    private void Log(string operation, long ledgerId, string? reference, long? amountMinor, string outcome, LogLevel level) =>
        _logger.Log(level, "Ledger operation {Operation} ledger={LedgerId} reference={Reference} amount={AmountMinor} outcome={Outcome}",
            operation, ledgerId, reference, amountMinor, outcome);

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
