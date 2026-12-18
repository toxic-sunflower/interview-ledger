using Ledger.Backend.Domain;

namespace Ledger.Backend.Tests;

public sealed class QueryTests(PostgresFixture db) : EngineTestBase(db)
{
    [Fact]
    public async Task GetLedger_returns_snapshot_with_derived_available()
    {
        var id = await CreateLedgerAsync(booked: 1000, reserved: 250);

        (await Engine.GetLedgerAsync(id)).Case().Should().Be(new LedgerSnapshot("EUR", 1000, 250, 750));
    }

    [Fact]
    public async Task GetLedger_unknown_ledger()
    {
        (await Engine.GetLedgerAsync(long.MaxValue)).Case().Should().BeOfType<LedgerNotFound>();
    }

    [Fact]
    public async Task ListTransactions_returns_all_in_creation_order_with_statuses()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var a = NewRef(); var b = NewRef(); var c = NewRef();
        await SuspendOkAsync(id, a, 10);
        await SuspendOkAsync(id, b, 20);
        await SuspendOkAsync(id, c, 30);
        await Engine.CommitAsync(id, a);
        await Engine.UnwindAsync(id, b);

        var list = (TransactionList)(await Engine.ListTransactionsAsync(id)).Case();

        list.Items.Should().Equal(
            new Transaction(a, 10, TransactionStatus.Committed),
            new Transaction(b, 20, TransactionStatus.Unwound),
            new Transaction(c, 30, TransactionStatus.Suspense));
    }

    [Fact]
    public async Task ListTransactions_is_empty_for_new_ledger_and_scoped_to_ledger()
    {
        var id = await CreateLedgerAsync();
        var other = await CreateLedgerAsync();
        await SuspendOkAsync(other, NewRef(), 10);

        var list = (TransactionList)(await Engine.ListTransactionsAsync(id)).Case();

        list.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task ListTransactions_unknown_ledger()
    {
        (await Engine.ListTransactionsAsync(long.MaxValue)).Case().Should().BeOfType<LedgerNotFound>();
    }
}

public sealed class ArgumentGuardTests(PostgresFixture db) : EngineTestBase(db)
{
    [Fact]
    public async Task Suspense_null_reference_throws()
    {
        var id = await CreateLedgerAsync();
        await ((Func<Task>)(() => Engine.SuspenseAsync(id, null!, 10))).Should().ThrowAsync<ArgumentNullException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\n")]
    public async Task Reference_empty_or_whitespace_throws(string reference)
    {
        var id = await CreateLedgerAsync();
        await ((Func<Task>)(() => Engine.SuspenseAsync(id, reference, 10))).Should().ThrowAsync<ArgumentException>();
        await ((Func<Task>)(() => Engine.CommitAsync(id, reference))).Should().ThrowAsync<ArgumentException>();
        await ((Func<Task>)(() => Engine.UnwindAsync(id, reference))).Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task Commit_and_unwind_null_reference_throw()
    {
        var id = await CreateLedgerAsync();
        await ((Func<Task>)(() => Engine.CommitAsync(id, null!))).Should().ThrowAsync<ArgumentNullException>();
        await ((Func<Task>)(() => Engine.UnwindAsync(id, null!))).Should().ThrowAsync<ArgumentNullException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(long.MinValue)]
    public async Task Suspense_non_positive_amount_throws_and_changes_nothing(long amount)
    {
        var id = await CreateLedgerAsync(booked: 100);

        await ((Func<Task>)(() => Engine.SuspenseAsync(id, NewRef(), amount))).Should().ThrowAsync<ArgumentOutOfRangeException>();

        (await SnapshotAsync(id)).Should().Be(new LedgerSnapshot("EUR", 100, 0, 100));
        (await TransactionCountAsync(id)).Should().Be(0);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task Non_positive_ledger_id_throws_for_every_operation(long ledgerId)
    {
        await ((Func<Task>)(() => Engine.SuspenseAsync(ledgerId, "r", 10))).Should().ThrowAsync<ArgumentOutOfRangeException>();
        await ((Func<Task>)(() => Engine.CommitAsync(ledgerId, "r"))).Should().ThrowAsync<ArgumentOutOfRangeException>();
        await ((Func<Task>)(() => Engine.UnwindAsync(ledgerId, "r"))).Should().ThrowAsync<ArgumentOutOfRangeException>();
        await ((Func<Task>)(() => Engine.GetLedgerAsync(ledgerId))).Should().ThrowAsync<ArgumentOutOfRangeException>();
        await ((Func<Task>)(() => Engine.ListTransactionsAsync(ledgerId))).Should().ThrowAsync<ArgumentOutOfRangeException>();
    }

    [Fact]
    public async Task Guard_clauses_throw_before_any_database_work()
    {
        // A data source that cannot connect: a guard failure must still be an argument exception, not a connection error.
        await using var dead = Npgsql.NpgsqlDataSource.Create("Host=127.0.0.1;Port=1;Username=x;Password=x;Database=x;Timeout=1");
        var engine = CreateEngine(dead);

        await ((Func<Task>)(() => engine.SuspenseAsync(1, " ", 10))).Should().ThrowAsync<ArgumentException>();
        await ((Func<Task>)(() => engine.SuspenseAsync(1, "r", 0))).Should().ThrowAsync<ArgumentOutOfRangeException>();
        await ((Func<Task>)(() => engine.CommitAsync(0, "r"))).Should().ThrowAsync<ArgumentOutOfRangeException>();
    }
}
