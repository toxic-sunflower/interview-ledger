using Ledger.Backend.Domain;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Ledger.Backend.Tests;

public sealed class RollbackTests(PostgresFixture db) : EngineTestBase(db)
{
    private async Task<(long Transactions, long Journal, LedgerSnapshot State, string Statuses)> Fingerprint(long id)
    {
        var statuses = await ScalarAsync<string>(
            """SELECT COALESCE(string_agg(reference || ':' || amount || ':' || status, ',' ORDER BY id), '') FROM "LedgerTransactions" WHERE ledger_id = @l""", ("l", id));
        return (await TransactionCountAsync(id), (await JournalAsync(id)).Count, await SnapshotAsync(id), statuses);
    }

    [Fact]
    public async Task Every_rejection_leaves_state_unchanged()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var committed = NewRef(); var open = NewRef();
        await SuspendOkAsync(id, committed, 100);
        await SuspendOkAsync(id, open, 200);
        await Engine.CommitAsync(id, committed);
        var before = await Fingerprint(id);

        (await Engine.SuspenseAsync(id, open, 999)).Case().Should().BeOfType<Conflict>();          // ReferenceReuse
        (await Engine.SuspenseAsync(id, NewRef(), 801)).Case().Should().BeOfType<Conflict>();       // InsufficientFunds
        (await Engine.UnwindAsync(id, committed)).Case().Should().BeOfType<Conflict>();             // FinalState
        (await Engine.CommitAsync(id, NewRef())).Case().Should().BeOfType<NotFound>();
        (await Engine.UnwindAsync(id, NewRef())).Case().Should().BeOfType<NotFound>();
        (await Engine.SuspenseAsync(id, open, 200)).Case().Should().BeOfType<Replayed>();
        (await Engine.CommitAsync(id, committed)).Case().Should().BeOfType<Replayed>();

        (await Fingerprint(id)).Should().Be(before);
    }

    [Fact]
    public async Task Unknown_ledger_writes_nothing_anywhere()
    {
        var before = await ScalarAsync<long>("""SELECT (SELECT count(*) FROM "LedgerTransactions") + (SELECT count(*) FROM "LedgerJournal")""");

        await Engine.SuspenseAsync(long.MaxValue, NewRef(), 10);
        await Engine.CommitAsync(long.MaxValue, NewRef());
        await Engine.UnwindAsync(long.MaxValue, NewRef());

        (await ScalarAsync<long>("""SELECT (SELECT count(*) FROM "LedgerTransactions") + (SELECT count(*) FROM "LedgerJournal")"""))
            .Should().Be(before);
    }

    [Fact]
    public async Task Insufficient_funds_does_not_leave_the_inserted_transaction_behind()
    {
        var id = await CreateLedgerAsync(booked: 10);
        var reference = NewRef();

        await Engine.SuspenseAsync(id, reference, 11);

        var list = (TransactionList)(await Engine.ListTransactionsAsync(id)).Case();
        list.Items.Should().BeEmpty();
        (await Engine.CommitAsync(id, reference)).Case().Should().BeOfType<NotFound>();
    }

    [Fact]
    public async Task Infrastructure_failure_is_an_exception_not_a_union_case()
    {
        await using var dead = NpgsqlDataSource.Create("Host=127.0.0.1;Port=1;Username=x;Password=x;Database=x;Timeout=2");
        var engine = CreateEngine(dead);

        var act = () => engine.SuspenseAsync(1, "r", 10);

        await act.Should().ThrowAsync<NpgsqlException>();
    }
}

public sealed class DurabilityTests(PostgresFixture db) : EngineTestBase(db)
{
    [Fact]
    public async Task Result_is_visible_to_a_new_connection_pool_after_return()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var reference = NewRef();
        await SuspendOkAsync(id, reference, 300);
        await Engine.CommitAsync(id, reference);
        await SuspendOkAsync(id, NewRef(), 100);

        await using var fresh = NpgsqlDataSource.Create(Db.ConnectionString);
        var other = CreateEngine(fresh);

        (await SnapshotAsync(id, other)).Should().Be(new LedgerSnapshot("EUR", 700, 100, 600));
        var list = (TransactionList)(await other.ListTransactionsAsync(id)).Case();
        list.Items.Should().HaveCount(2);
        list.Items[0].Should().Be(new Transaction(reference, 300, TransactionStatus.Committed));
        (await other.CommitAsync(id, reference)).Case().Should().BeOfType<Replayed>();
    }

    [Fact]
    public async Task State_survives_closing_every_pooled_connection()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        await SuspendOkAsync(id, NewRef(), 250);

        NpgsqlConnection.ClearAllPools();

        (await SnapshotAsync(id)).Should().Be(new LedgerSnapshot("EUR", 1000, 250, 750));
        (await JournalAsync(id)).Should().HaveCount(1);
    }

    [Fact]
    public async Task Result_is_returned_only_after_commit()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var reference = NewRef();

        var created = (await Engine.SuspenseAsync(id, reference, 300)).Case();

        created.Should().BeOfType<Created>();
        // Visible to an independent session with default read-committed isolation at the moment the call returned.
        await using var conn = await Db.DataSource.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(
            """SELECT reserved FROM "LedgerState" WHERE ledger_id = @l""", conn);
        cmd.Parameters.AddWithValue("l", id);
        ((long)(await cmd.ExecuteScalarAsync())!).Should().Be(300);
    }
}

public sealed class MigrationTests(PostgresFixture db) : EngineTestBase(db)
{
    [Fact]
    public async Task Migrate_is_repeatable_and_keeps_the_seed_ledger()
    {
        Ledger.Backend.Core.Persistence.LedgerMigrator.Migrate(Db.ConnectionString);
        Ledger.Backend.Core.Persistence.LedgerMigrator.Migrate(Db.ConnectionString);

        (await ScalarAsync<long>("""SELECT count(*) FROM "Ledgers" WHERE id = 1 AND currency = 'EUR'""")).Should().Be(1);
        (await ScalarAsync<long>("""SELECT count(*) FROM "LedgerState" WHERE ledger_id = 1""")).Should().Be(1);
    }

    [Fact]
    public async Task Seed_ledger_has_id_1_and_the_initial_balances()
    {
        (await ScalarAsync<long>("""SELECT booked FROM "LedgerState" WHERE ledger_id = 1""")).Should().Be(100_000);
        (await ScalarAsync<long>("""SELECT reserved FROM "LedgerState" WHERE ledger_id = 1""")).Should().Be(0);
        (await CreateLedgerAsync()).Should().BeGreaterThan(1);
    }

    [Fact]
    public async Task Migrate_does_not_reset_balances()
    {
        var id = await CreateLedgerAsync(booked: 777, reserved: 7);

        Ledger.Backend.Core.Persistence.LedgerMigrator.Migrate(Db.ConnectionString);

        (await SnapshotAsync(id)).Should().Be(new LedgerSnapshot("EUR", 777, 7, 770));
    }
}

public sealed class LoggingTests(PostgresFixture db) : EngineTestBase(db)
{
    private const string Template = "Ledger operation {Operation} ledger={LedgerId} reference={Reference} amount={AmountMinor} outcome={Outcome}";

    private LogEntry Single(string operation, string outcome) =>
        Logs.Entries.Should().ContainSingle(e => (string)e.State["Operation"]! == operation && (string)e.State["Outcome"]! == outcome).Subject;

    [Fact]
    public async Task Created_is_logged_as_information_with_all_fields()
    {
        var id = await CreateLedgerAsync();
        var reference = NewRef();

        await Engine.SuspenseAsync(id, reference, 123);

        var e = Single("Suspense", "Created");
        e.Level.Should().Be(LogLevel.Information);
        e.State["{OriginalFormat}"].Should().Be(Template);
        e.State["LedgerId"].Should().Be(id);
        e.State["Reference"].Should().Be(reference);
        e.State["AmountMinor"].Should().Be(123L);
        e.Message.Should().Contain($"reference={reference}").And.Contain("amount=123").And.Contain("outcome=Created");
    }

    [Fact]
    public async Task Replay_and_done_are_information()
    {
        var id = await CreateLedgerAsync();
        var reference = NewRef();
        await Engine.SuspenseAsync(id, reference, 10);
        await Engine.SuspenseAsync(id, reference, 10);
        await Engine.CommitAsync(id, reference);

        Single("Suspense", "Replayed").Level.Should().Be(LogLevel.Information);
        Single("Commit", "Done").Level.Should().Be(LogLevel.Information);
    }

    [Fact]
    public async Task Rejections_are_warnings_with_conflict_reason()
    {
        var id = await CreateLedgerAsync(booked: 100);
        var reference = NewRef();
        await Engine.SuspenseAsync(id, reference, 10);
        await Engine.SuspenseAsync(id, reference, 11);
        await Engine.SuspenseAsync(id, NewRef(), 1000);
        await Engine.CommitAsync(id, NewRef());
        await Engine.UnwindAsync(id, reference);
        await Engine.CommitAsync(id, reference);
        await Engine.SuspenseAsync(long.MaxValue, NewRef(), 1);

        Single("Suspense", "Conflict:ReferenceReuse").Level.Should().Be(LogLevel.Warning);
        Single("Suspense", "Conflict:InsufficientFunds").Level.Should().Be(LogLevel.Warning);
        Single("Commit", "NotFound").Level.Should().Be(LogLevel.Warning);
        Single("Commit", "Conflict:FinalState").Level.Should().Be(LogLevel.Warning);
        Single("Suspense", "LedgerNotFound").Level.Should().Be(LogLevel.Warning);
    }

    [Fact]
    public async Task Unwind_outcomes_are_logged()
    {
        var id = await CreateLedgerAsync();
        var done = NewRef(); var committed = NewRef();
        await Engine.SuspenseAsync(id, done, 10);
        await Engine.SuspenseAsync(id, committed, 10);
        await Engine.CommitAsync(id, committed);
        await Engine.UnwindAsync(id, done);
        await Engine.UnwindAsync(id, done);
        await Engine.UnwindAsync(id, committed);
        await Engine.UnwindAsync(id, NewRef());

        Single("Unwind", "Done").Level.Should().Be(LogLevel.Information);
        Single("Unwind", "Replayed").Level.Should().Be(LogLevel.Information);
        Single("Unwind", "Conflict:FinalState").Level.Should().Be(LogLevel.Warning);
        Single("Unwind", "NotFound").Level.Should().Be(LogLevel.Warning);
    }

    [Fact]
    public async Task Ledger_not_found_is_logged_as_warning_for_every_operation()
    {
        const long missing = long.MaxValue;

        await Engine.CommitAsync(missing, "r");
        await Engine.UnwindAsync(missing, "r");
        await Engine.GetLedgerAsync(missing);
        await Engine.ListTransactionsAsync(missing);

        foreach (var op in new[] { "Commit", "Unwind", "GetLedger", "ListTransactions" })
        {
            var e = Single(op, "LedgerNotFound");
            e.Level.Should().Be(LogLevel.Warning);
            e.State["LedgerId"].Should().Be(missing);
        }
    }

    [Fact]
    public async Task Commit_and_unwind_entries_carry_the_reference()
    {
        var id = await CreateLedgerAsync();
        var reference = NewRef();
        await Engine.SuspenseAsync(id, reference, 10);
        await Engine.CommitAsync(id, reference);

        Single("Commit", "Done").State["Reference"].Should().Be(reference);
    }

    [Fact]
    public async Task Queries_are_logged_without_reference_and_amount()
    {
        var id = await CreateLedgerAsync();

        await Engine.GetLedgerAsync(id);
        await Engine.ListTransactionsAsync(id);

        foreach (var (op, outcome) in new[] { ("GetLedger", "LedgerSnapshot"), ("ListTransactions", "TransactionList") })
        {
            var e = Single(op, outcome);
            e.Level.Should().Be(LogLevel.Information);
            e.State["LedgerId"].Should().Be(id);
            e.State.GetValueOrDefault("Reference").Should().BeNull();
            e.State.GetValueOrDefault("AmountMinor").Should().BeNull();
        }
    }

    [Fact]
    public async Task Each_call_produces_exactly_one_entry()
    {
        var id = await CreateLedgerAsync();

        await Engine.SuspenseAsync(id, NewRef(), 5);
        await Engine.GetLedgerAsync(id);

        Logs.Entries.Where(e => e.State.ContainsKey("Operation")).Should().HaveCount(2);
    }
}
