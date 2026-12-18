using Dapper;
using Ledger.Backend.Domain;
using Npgsql;

namespace Ledger.Backend.Core.Persistence;

internal sealed record TransactionRow(string Reference, long Amount, string Status)
{
    public Transaction ToDomain() => new(Reference, Amount, Enum.Parse<TransactionStatus>(Status));
}

internal sealed record StateRow(long Booked, long Reserved);

internal sealed record SnapshotRow(string Currency, long Booked, long Reserved);

internal sealed record ChangedTransactionRow(long Id, long Amount);

/// <summary>All Dapper calls of the ledger. Every method runs inside the caller's transaction.</summary>
internal static class LedgerStore
{
    public static async Task<bool> LedgerExistsAsync(NpgsqlConnection c, NpgsqlTransaction t, long ledgerId, CancellationToken ct) =>
        await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(LedgerSql.LedgerExists, new { ledger_id = ledgerId }, t, cancellationToken: ct)) is not null;

    public static async Task<bool> StateExistsAsync(NpgsqlConnection c, NpgsqlTransaction t, long ledgerId, CancellationToken ct) =>
        await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(LedgerSql.StateExists, new { ledger_id = ledgerId }, t, cancellationToken: ct)) is not null;

    public static Task<long?> InsertTransactionAsync(NpgsqlConnection c, NpgsqlTransaction t, long ledgerId, string reference, long amount, CancellationToken ct) =>
        c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(LedgerSql.InsertTransaction, new { ledger_id = ledgerId, reference, amount }, t, cancellationToken: ct));

    public static Task<TransactionRow?> GetTransactionAsync(NpgsqlConnection c, NpgsqlTransaction t, long ledgerId, string reference, CancellationToken ct) =>
        c.QuerySingleOrDefaultAsync<TransactionRow>(new CommandDefinition(LedgerSql.SelectTransaction, new { ledger_id = ledgerId, reference }, t, cancellationToken: ct));

    public static Task<ChangedTransactionRow?> CommitTransactionAsync(NpgsqlConnection c, NpgsqlTransaction t, long ledgerId, string reference, CancellationToken ct) =>
        c.QuerySingleOrDefaultAsync<ChangedTransactionRow>(new CommandDefinition(LedgerSql.CommitTransaction, new { ledger_id = ledgerId, reference }, t, cancellationToken: ct));

    public static Task<ChangedTransactionRow?> UnwindTransactionAsync(NpgsqlConnection c, NpgsqlTransaction t, long ledgerId, string reference, CancellationToken ct) =>
        c.QuerySingleOrDefaultAsync<ChangedTransactionRow>(new CommandDefinition(LedgerSql.UnwindTransaction, new { ledger_id = ledgerId, reference }, t, cancellationToken: ct));

    public static Task<StateRow?> ReserveFundsAsync(NpgsqlConnection c, NpgsqlTransaction t, long ledgerId, long amount, CancellationToken ct) =>
        c.QuerySingleOrDefaultAsync<StateRow>(new CommandDefinition(LedgerSql.ReserveFunds, new { ledger_id = ledgerId, amount }, t, cancellationToken: ct));

    public static Task<StateRow?> SettleCommitAsync(NpgsqlConnection c, NpgsqlTransaction t, long ledgerId, long amount, CancellationToken ct) =>
        c.QuerySingleOrDefaultAsync<StateRow>(new CommandDefinition(LedgerSql.SettleCommit, new { ledger_id = ledgerId, amount }, t, cancellationToken: ct));

    public static Task<StateRow?> ReleaseReserveAsync(NpgsqlConnection c, NpgsqlTransaction t, long ledgerId, long amount, CancellationToken ct) =>
        c.QuerySingleOrDefaultAsync<StateRow>(new CommandDefinition(LedgerSql.ReleaseReserve, new { ledger_id = ledgerId, amount }, t, cancellationToken: ct));

    public static Task InsertJournalAsync(NpgsqlConnection c, NpgsqlTransaction t, long ledgerId, long transactionId, string operation, long amount, StateRow state, CancellationToken ct) =>
        c.ExecuteAsync(new CommandDefinition(LedgerSql.InsertJournal,
            new { ledger_id = ledgerId, transaction_id = transactionId, operation, amount, booked_after = state.Booked, reserved_after = state.Reserved }, t, cancellationToken: ct));

    public static Task<SnapshotRow?> GetSnapshotAsync(NpgsqlConnection c, NpgsqlTransaction t, long ledgerId, CancellationToken ct) =>
        c.QuerySingleOrDefaultAsync<SnapshotRow>(new CommandDefinition(LedgerSql.SelectSnapshot, new { ledger_id = ledgerId }, t, cancellationToken: ct));

    public static async Task<IReadOnlyList<TransactionRow>> ListTransactionsAsync(NpgsqlConnection c, NpgsqlTransaction t, long ledgerId, CancellationToken ct) =>
        (await c.QueryAsync<TransactionRow>(new CommandDefinition(LedgerSql.ListTransactions, new { ledger_id = ledgerId }, t, cancellationToken: ct))).AsList();
}
