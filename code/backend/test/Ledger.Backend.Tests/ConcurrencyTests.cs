using Ledger.Backend.Domain;

namespace Ledger.Backend.Tests;

public sealed class ConcurrencyTests(PostgresFixture db) : EngineTestBase(db)
{
    private const int Parallel = 24;

    private static Task<T[]> RunTogether<T>(int n, Func<int, Task<T>> work)
    {
        var gate = new TaskCompletionSource();
        var tasks = Enumerable.Range(0, n).Select(i => Task.Run(async () => { await gate.Task; return await work(i); })).ToArray();
        gate.SetResult();
        return Task.WhenAll(tasks);
    }

    [Fact]
    public async Task Parallel_creates_with_one_reference_take_effect_once()
    {
        var id = await CreateLedgerAsync(booked: 10_000);
        var reference = NewRef();

        var results = await RunTogether(Parallel, _ => Engine.SuspenseAsync(id, reference, 100));

        var cases = results.Select(r => r.Case()).ToList();
        cases.OfType<Created>().Should().HaveCount(1);
        cases.OfType<Replayed>().Should().HaveCount(Parallel - 1);
        (await SnapshotAsync(id)).ReservedMinor.Should().Be(100);
        (await TransactionCountAsync(id)).Should().Be(1);
        (await JournalAsync(id)).Should().HaveCount(1);
    }

    [Fact]
    public async Task Parallel_creates_with_one_reference_and_different_amounts_yield_one_winner()
    {
        var id = await CreateLedgerAsync(booked: 10_000);
        var reference = NewRef();

        var results = await RunTogether(Parallel, i => Engine.SuspenseAsync(id, reference, 100 + i));

        var cases = results.Select(r => r.Case()).ToList();
        cases.OfType<Created>().Should().HaveCount(1);
        cases.OfType<Conflict>().Should().OnlyContain(c => c.Reason == ConflictReason.ReferenceReuse);
        cases.OfType<Replayed>().Count().Should().BeLessThanOrEqualTo(1);
        (await TransactionCountAsync(id)).Should().Be(1);
        await AssertConsistentAsync(id);
    }

    [Fact]
    public async Task Parallel_creates_with_one_reference_when_funds_are_insufficient_never_reserve()
    {
        var id = await CreateLedgerAsync(booked: 50);
        var reference = NewRef();

        var results = await RunTogether(Parallel, _ => Engine.SuspenseAsync(id, reference, 100));

        results.Select(r => r.Case()).Should().AllSatisfy(c =>
            c.Should().BeOfType<Conflict>().Which.Reason.Should().Be(ConflictReason.InsufficientFunds));
        (await TransactionCountAsync(id)).Should().Be(0);
        (await SnapshotAsync(id)).ReservedMinor.Should().Be(0);
    }

    [Fact]
    public async Task Parallel_commit_on_one_suspense_takes_effect_once()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var reference = NewRef();
        await SuspendOkAsync(id, reference, 300);

        var results = await RunTogether(Parallel, _ => Engine.CommitAsync(id, reference));

        var cases = results.Select(r => r.Case()).ToList();
        cases.OfType<Done>().Should().HaveCount(1);
        cases.OfType<Replayed>().Should().HaveCount(Parallel - 1);
        (await SnapshotAsync(id)).Should().Be(new LedgerSnapshot("EUR", 700, 0, 700));
        (await JournalAsync(id)).Should().HaveCount(2);
    }

    [Fact]
    public async Task Parallel_unwind_on_one_suspense_takes_effect_once()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var reference = NewRef();
        await SuspendOkAsync(id, reference, 300);

        var results = await RunTogether(Parallel, _ => Engine.UnwindAsync(id, reference));

        var cases = results.Select(r => r.Case()).ToList();
        cases.OfType<Done>().Should().HaveCount(1);
        cases.OfType<Replayed>().Should().HaveCount(Parallel - 1);
        (await SnapshotAsync(id)).Should().Be(new LedgerSnapshot("EUR", 1000, 0, 1000));
    }

    [Fact]
    public async Task Competing_commit_and_unwind_on_one_suspense_has_exactly_one_winner()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var reference = NewRef();
        await SuspendOkAsync(id, reference, 300);

        var results = await RunTogether(Parallel, i => i % 2 == 0
            ? Task.Run(async () => (await Engine.CommitAsync(id, reference)).Case())
            : Task.Run(async () => (await Engine.UnwindAsync(id, reference)).Case()));

        results.OfType<Done>().Should().HaveCount(1);
        results.Where(c => c is not Done).Should().AllSatisfy(c =>
        {
            if (c is Conflict k) k.Reason.Should().Be(ConflictReason.FinalState);
            else c.Should().BeOfType<Replayed>();
        });
        var winner = results.OfType<Done>().Single().Transaction.Status;
        var s = await SnapshotAsync(id);
        s.Should().Be(winner == TransactionStatus.Committed
            ? new LedgerSnapshot("EUR", 700, 0, 700)
            : new LedgerSnapshot("EUR", 1000, 0, 1000));
        (await JournalAsync(id)).Should().HaveCount(2);
    }

    [Fact]
    public async Task Many_parallel_suspenses_all_succeed_when_funds_suffice()
    {
        var id = await CreateLedgerAsync(booked: 100_000);

        var results = await RunTogether(100, i => Engine.SuspenseAsync(id, $"p-{Guid.NewGuid():N}", 100));

        results.Select(r => r.Case()).Should().AllBeOfType<Created>();
        (await SnapshotAsync(id)).Should().Be(new LedgerSnapshot("EUR", 100_000, 10_000, 90_000));
        (await JournalAsync(id)).Should().HaveCount(100);
        await AssertConsistentAsync(id);
    }

    [Fact]
    public async Task Many_parallel_suspenses_never_overdraw()
    {
        var id = await CreateLedgerAsync(booked: 1000);

        var results = await RunTogether(60, i => Engine.SuspenseAsync(id, $"p-{Guid.NewGuid():N}", 100));

        var cases = results.Select(r => r.Case()).ToList();
        cases.OfType<Created>().Should().HaveCount(10);
        cases.OfType<Conflict>().Should().HaveCount(50).And.OnlyContain(c => c.Reason == ConflictReason.InsufficientFunds);
        (await SnapshotAsync(id)).Should().Be(new LedgerSnapshot("EUR", 1000, 1000, 0));
        (await TransactionCountAsync(id)).Should().Be(10);
        await AssertConsistentAsync(id);
    }

    [Fact]
    public async Task Parallel_mixed_operations_keep_state_consistent_without_deadlocks()
    {
        var id = await CreateLedgerAsync(booked: 100_000);
        var refs = Enumerable.Range(0, 40).Select(_ => NewRef()).ToArray();
        foreach (var r in refs) await SuspendOkAsync(id, r, 100);

        var ops = await RunTogether(120, async i =>
        {
            var r = refs[i % refs.Length];
            return (i % 3) switch
            {
                0 => (await Engine.CommitAsync(id, r)).Case(),
                1 => (await Engine.UnwindAsync(id, r)).Case(),
                _ => (await Engine.SuspenseAsync(id, $"n-{Guid.NewGuid():N}", 50)).Case(),
            };
        });

        ops.Should().NotBeEmpty();
        var list = (TransactionList)(await Engine.ListTransactionsAsync(id)).Case();
        var committed = list.Items.Where(t => t.Status == TransactionStatus.Committed).Sum(t => t.AmountMinor);
        (await SnapshotAsync(id)).BookedMinor.Should().Be(100_000 - committed);
        await AssertConsistentAsync(id);
        var j = await JournalAsync(id);
        j.GroupBy(x => x.TransactionId).Should().OnlyContain(g =>
            g.Count(x => x.Operation == "Suspense") == 1 && g.Count(x => x.Operation != "Suspense") <= 1);
    }

    [Fact]
    public async Task Parallel_operations_on_different_ledgers_do_not_interfere()
    {
        var a = await CreateLedgerAsync(booked: 1000);
        var b = await CreateLedgerAsync(booked: 1000);

        await RunTogether(40, i => Engine.SuspenseAsync(i % 2 == 0 ? a : b, $"x-{Guid.NewGuid():N}", 10));

        (await SnapshotAsync(a)).ReservedMinor.Should().Be(200);
        (await SnapshotAsync(b)).ReservedMinor.Should().Be(200);
    }
}
