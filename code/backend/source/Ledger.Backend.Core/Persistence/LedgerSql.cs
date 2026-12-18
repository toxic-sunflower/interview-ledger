namespace Ledger.Backend.Core.Persistence;

internal static class LedgerSql
{
    public const string LedgerExists = """SELECT id FROM "Ledgers" WHERE id = @ledger_id""";

    public const string StateExists = """SELECT id FROM "LedgerState" WHERE ledger_id = @ledger_id""";

    public const string InsertTransaction = """
        INSERT INTO "LedgerTransactions" (ledger_id, reference, amount, status, created_at, updated_at)
        VALUES (@ledger_id, @reference, @amount, 'Suspense', now(), now())
        ON CONFLICT (ledger_id, reference) DO NOTHING
        RETURNING id
        """;

    public const string SelectTransaction = """
        SELECT reference, amount, status FROM "LedgerTransactions"
        WHERE ledger_id = @ledger_id AND reference = @reference
        """;

    public const string CommitTransaction = """
        UPDATE "LedgerTransactions" SET status = 'Committed', updated_at = now()
        WHERE ledger_id = @ledger_id AND reference = @reference AND status = 'Suspense'
        RETURNING id, amount
        """;

    public const string UnwindTransaction = """
        UPDATE "LedgerTransactions" SET status = 'Unwound', updated_at = now()
        WHERE ledger_id = @ledger_id AND reference = @reference AND status = 'Suspense'
        RETURNING id, amount
        """;

    public const string ReserveFunds = """
        UPDATE "LedgerState" SET reserved = reserved + @amount, updated_at = now()
        WHERE ledger_id = @ledger_id AND booked - reserved >= @amount
        RETURNING booked, reserved
        """;

    public const string SettleCommit = """
        UPDATE "LedgerState" SET booked = booked - @amount, reserved = reserved - @amount, updated_at = now()
        WHERE ledger_id = @ledger_id
        RETURNING booked, reserved
        """;

    public const string ReleaseReserve = """
        UPDATE "LedgerState" SET reserved = reserved - @amount, updated_at = now()
        WHERE ledger_id = @ledger_id
        RETURNING booked, reserved
        """;

    public const string InsertJournal = """
        INSERT INTO "LedgerJournal" (ledger_id, transaction_id, operation, amount, booked_after, reserved_after, created_at)
        VALUES (@ledger_id, @transaction_id, @operation, @amount, @booked_after, @reserved_after, now())
        """;

    public const string SelectSnapshot = """
        SELECT l.currency, s.booked, s.reserved
        FROM "Ledgers" l JOIN "LedgerState" s ON s.ledger_id = l.id
        WHERE l.id = @ledger_id
        """;

    public const string ListTransactions = """
        SELECT reference, amount, status FROM "LedgerTransactions"
        WHERE ledger_id = @ledger_id ORDER BY id
        """;
}
