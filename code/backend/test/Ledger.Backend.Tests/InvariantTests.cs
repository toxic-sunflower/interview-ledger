using Ledger.Backend.Domain;
using Npgsql;

namespace Ledger.Backend.Tests;

public sealed class InvariantTests(PostgresFixture db) : EngineTestBase(db)
{
    private async Task AssertDbRejectsAsync(string sql, params (string, object)[] args)
    {
        var act = () => ExecAsync(sql, args);
        (await act.Should().ThrowAsync<PostgresException>())
            .Which.SqlState.Should().BeOneOf("23514", "23505", "23503");
    }

    // INV-1
    [Theory]
    [InlineData(-1, 0)]
    [InlineData(10, -1)]
    [InlineData(10, 11)]
    public async Task Inv1_state_check_constraints(long booked, long reserved)
    {
        var id = await CreateLedgerAsync(booked: 100);
        await AssertDbRejectsAsync(
            """UPDATE "LedgerState" SET booked = @b, reserved = @r WHERE ledger_id = @l""",
            ("b", booked), ("r", reserved), ("l", id));
    }

    // INV-2
    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task Inv2_amount_must_be_positive(long amount)
    {
        var id = await CreateLedgerAsync();
        await AssertDbRejectsAsync(
            """INSERT INTO "LedgerTransactions" (ledger_id, reference, amount, status, created_at, updated_at) VALUES (@l, @r, @a, 'Suspense', now(), now())""",
            ("l", id), ("r", NewRef()), ("a", amount));
    }

    [Fact]
    public async Task Transaction_check_constraints_on_status_and_reference()
    {
        var id = await CreateLedgerAsync();
        await AssertDbRejectsAsync(
            """INSERT INTO "LedgerTransactions" (ledger_id, reference, amount, status, created_at, updated_at) VALUES (@l, @r, 10, 'Bogus', now(), now())""",
            ("l", id), ("r", NewRef()));
        await AssertDbRejectsAsync(
            """INSERT INTO "LedgerTransactions" (ledger_id, reference, amount, status, created_at, updated_at) VALUES (@l, '', 10, 'Suspense', now(), now())""",
            ("l", id));
    }

    // INV-3
    [Fact]
    public async Task Inv3_ledger_reference_pair_is_unique()
    {
        var id = await CreateLedgerAsync();
        var reference = NewRef();
        const string sql = """INSERT INTO "LedgerTransactions" (ledger_id, reference, amount, status, created_at, updated_at) VALUES (@l, @r, 10, 'Suspense', now(), now())""";
        await ExecAsync(sql, ("l", id), ("r", reference));
        await AssertDbRejectsAsync(sql, ("l", id), ("r", reference));
    }

    [Fact]
    public async Task Ledger_state_is_unique_per_ledger()
    {
        var id = await CreateLedgerAsync();
        await AssertDbRejectsAsync(
            """INSERT INTO "LedgerState" (ledger_id, booked, reserved, created_at, updated_at) VALUES (@l, 0, 0, now(), now())""", ("l", id));
    }

    // INV-4
    [Fact]
    public async Task Inv4_available_is_not_stored()
    {
        var columns = await ScalarAsync<long>(
            """SELECT count(*) FROM information_schema.columns WHERE lower(table_name) = 'ledgerstate' AND column_name ILIKE '%available%'""");
        columns.Should().Be(0);
    }

    [Fact]
    public async Task Tables_follow_naming_and_audit_columns()
    {
        foreach (var table in new[] { "Ledgers", "LedgerState", "LedgerTransactions" })
        {
            var n = await ScalarAsync<long>(
                """SELECT count(*) FROM information_schema.columns WHERE table_name = @t AND column_name IN ('id','created_at','updated_at') AND is_nullable = 'NO'""",
                ("t", table));
            n.Should().Be(3, table);
        }
        (await ScalarAsync<long>(
            """SELECT count(*) FROM information_schema.columns WHERE table_name = 'LedgerJournal' AND column_name = 'updated_at'""")).Should().Be(0);
        (await ScalarAsync<long>(
            """SELECT count(*) FROM information_schema.columns WHERE table_name = 'LedgerJournal' AND column_name IN ('id','created_at','ledger_id','transaction_id','operation','amount','booked_after','reserved_after')""")).Should().Be(8);
    }

    // INV-5
    [Fact]
    public async Task Inv5_final_status_never_changes()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var committed = NewRef(); var unwound = NewRef();
        await SuspendOkAsync(id, committed, 100);
        await SuspendOkAsync(id, unwound, 200);
        await Engine.CommitAsync(id, committed);
        await Engine.UnwindAsync(id, unwound);

        await Engine.UnwindAsync(id, committed);
        await Engine.CommitAsync(id, unwound);
        await Engine.SuspenseAsync(id, committed, 100);
        await Engine.SuspenseAsync(id, unwound, 200);

        var list = (TransactionList)(await Engine.ListTransactionsAsync(id)).Case();
        list.Items.Should().Equal(
            new Transaction(committed, 100, TransactionStatus.Committed),
            new Transaction(unwound, 200, TransactionStatus.Unwound));
        (await SnapshotAsync(id)).Should().Be(new LedgerSnapshot("EUR", 900, 0, 900));
    }

    // INV-6
    [Fact]
    public async Task Inv6_reserved_equals_sum_of_suspense_after_mixed_operations()
    {
        var id = await CreateLedgerAsync(booked: 10_000);
        var refs = Enumerable.Range(0, 12).Select(_ => NewRef()).ToArray();
        for (var i = 0; i < refs.Length; i++) await SuspendOkAsync(id, refs[i], 100 + i);
        await Engine.CommitAsync(id, refs[0]);
        await Engine.CommitAsync(id, refs[3]);
        await Engine.UnwindAsync(id, refs[1]);
        await Engine.UnwindAsync(id, refs[7]);
        await Engine.SuspenseAsync(id, refs[5], 99999);
        await Engine.CommitAsync(id, refs[1]);

        await AssertConsistentAsync(id);
        (await SnapshotAsync(id)).BookedMinor.Should().Be(10_000 - 100 - 103);
    }

    // INV-7
    [Fact]
    public async Task Inv7_journal_rows_are_not_changed_by_replays_and_rejections()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var reference = NewRef();
        await SuspendOkAsync(id, reference, 300);
        await Engine.CommitAsync(id, reference);
        var before = await JournalAsync(id);

        await Engine.SuspenseAsync(id, reference, 300);
        await Engine.SuspenseAsync(id, reference, 1);
        await Engine.CommitAsync(id, reference);
        await Engine.UnwindAsync(id, reference);
        await Engine.CommitAsync(id, NewRef());
        await Engine.SuspenseAsync(id, NewRef(), 99999);

        (await JournalAsync(id)).Should().Equal(before);
    }

    // INV-8
    [Fact]
    public async Task Inv8_one_suspense_row_and_at_most_one_final_row_per_transaction()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var a = NewRef(); var b = NewRef(); var c = NewRef();
        await SuspendOkAsync(id, a, 10);
        await SuspendOkAsync(id, b, 20);
        await SuspendOkAsync(id, c, 30);
        await Engine.CommitAsync(id, a);
        await Engine.CommitAsync(id, a);
        await Engine.UnwindAsync(id, a);
        await Engine.UnwindAsync(id, b);
        await Engine.UnwindAsync(id, b);
        await Engine.SuspenseAsync(id, c, 30);

        var j = await JournalAsync(id);

        var perTx = j.GroupBy(x => x.TransactionId).ToList();
        perTx.Should().HaveCount(3);
        foreach (var g in perTx)
        {
            g.Count(x => x.Operation == "Suspense").Should().Be(1);
            g.Count(x => x.Operation is "Commit" or "Unwind").Should().BeLessThanOrEqualTo(1);
        }
        j.Count(x => x.Operation == "Commit").Should().Be(1);
        j.Count(x => x.Operation == "Unwind").Should().Be(1);
    }

    [Fact]
    public async Task Journal_balances_follow_the_sequence_of_changes()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var a = NewRef(); var b = NewRef();
        await SuspendOkAsync(id, a, 100);
        await SuspendOkAsync(id, b, 50);
        await Engine.CommitAsync(id, a);
        await Engine.UnwindAsync(id, b);

        var j = await JournalAsync(id);

        j.Select(x => (x.Operation, x.BookedAfter, x.ReservedAfter)).Should().Equal(
            ("Suspense", 1000L, 100L),
            ("Suspense", 1000L, 150L),
            ("Commit", 900L, 50L),
            ("Unwind", 900L, 0L));
    }

    // INV-7 (database level)
    [Fact]
    public async Task Inv7_db_rejects_update_and_delete_of_journal_rows()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        await SuspendOkAsync(id, NewRef(), 10);

        await AssertDbRejectsAsync("""UPDATE "LedgerJournal" SET amount = 1 WHERE ledger_id = @l""", ("l", id));
        await AssertDbRejectsAsync("""DELETE FROM "LedgerJournal" WHERE ledger_id = @l""", ("l", id));
    }

    // INV-8 (database level)
    [Fact]
    public async Task Inv8_db_rejects_a_second_suspense_row_and_a_second_final_row()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var reference = NewRef();
        await SuspendOkAsync(id, reference, 10);
        await Engine.CommitAsync(id, reference);
        var transactionId = (await JournalAsync(id)).First().TransactionId;
        const string insert =
            """INSERT INTO "LedgerJournal" (ledger_id, transaction_id, operation, amount, booked_after, reserved_after, created_at) VALUES (@l, @t, @o, 10, 0, 0, now())""";

        await AssertDbRejectsAsync(insert, ("l", id), ("t", transactionId), ("o", "Suspense"));
        await AssertDbRejectsAsync(insert, ("l", id), ("t", transactionId), ("o", "Unwind"));
    }
}
