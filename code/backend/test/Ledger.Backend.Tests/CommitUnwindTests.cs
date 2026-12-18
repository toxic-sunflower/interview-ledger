using Ledger.Backend.Domain;

namespace Ledger.Backend.Tests;

public sealed class CommitTests(PostgresFixture db) : EngineTestBase(db)
{
    [Fact]
    public async Task Commit_moves_money_out_and_keeps_available()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var reference = NewRef();
        await SuspendOkAsync(id, reference, 300);

        var r = await Engine.CommitAsync(id, reference);

        r.Case().Should().BeOfType<Done>().Which.Transaction
            .Should().Be(new Transaction(reference, 300, TransactionStatus.Committed));
        (await SnapshotAsync(id)).Should().Be(new LedgerSnapshot("EUR", 700, 0, 700));
    }

    [Fact]
    public async Task Commit_writes_journal_row()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var reference = NewRef();
        await SuspendOkAsync(id, reference, 300);
        await Engine.CommitAsync(id, reference);

        var j = await JournalAsync(id);

        j.Should().HaveCount(2);
        j[1].Should().BeEquivalentTo(new { Operation = "Commit", Amount = 300L, BookedAfter = 700L, ReservedAfter = 0L });
        j[1].TransactionId.Should().Be(j[0].TransactionId);
    }

    [Fact]
    public async Task Commit_replay_returns_replayed_and_changes_nothing()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var reference = NewRef();
        await SuspendOkAsync(id, reference, 300);
        await Engine.CommitAsync(id, reference);

        var r = await Engine.CommitAsync(id, reference);

        r.Case().Should().BeOfType<Replayed>().Which.Transaction.Should().Be(new Transaction(reference, 300, TransactionStatus.Committed));
        (await SnapshotAsync(id)).Should().Be(new LedgerSnapshot("EUR", 700, 0, 700));
        (await JournalAsync(id)).Should().HaveCount(2);
    }

    [Fact]
    public async Task Commit_unknown_reference_is_not_found()
    {
        var id = await CreateLedgerAsync();

        (await Engine.CommitAsync(id, NewRef())).Case().Should().BeOfType<NotFound>();
        (await JournalAsync(id)).Should().BeEmpty();
    }

    [Fact]
    public async Task Commit_reference_of_another_ledger_is_not_found()
    {
        var a = await CreateLedgerAsync();
        var b = await CreateLedgerAsync();
        var reference = NewRef();
        await SuspendOkAsync(a, reference, 100);

        (await Engine.CommitAsync(b, reference)).Case().Should().BeOfType<NotFound>();
        (await SnapshotAsync(a)).ReservedMinor.Should().Be(100);
    }

    [Fact]
    public async Task Commit_after_unwind_is_final_state_conflict()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var reference = NewRef();
        await SuspendOkAsync(id, reference, 300);
        await Engine.UnwindAsync(id, reference);

        var r = await Engine.CommitAsync(id, reference);

        r.Case().Should().BeOfType<Conflict>().Which.Reason.Should().Be(ConflictReason.FinalState);
        (await SnapshotAsync(id)).Should().Be(new LedgerSnapshot("EUR", 1000, 0, 1000));
        (await JournalAsync(id)).Should().HaveCount(2);
    }

    [Fact]
    public async Task Commit_unknown_ledger_is_ledger_not_found()
    {
        (await Engine.CommitAsync(long.MaxValue, NewRef())).Case().Should().BeOfType<LedgerNotFound>();
    }
}

public sealed class UnwindTests(PostgresFixture db) : EngineTestBase(db)
{
    [Fact]
    public async Task Unwind_releases_reservation_and_keeps_booked()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var reference = NewRef();
        await SuspendOkAsync(id, reference, 300);

        var r = await Engine.UnwindAsync(id, reference);

        r.Case().Should().BeOfType<Done>().Which.Transaction
            .Should().Be(new Transaction(reference, 300, TransactionStatus.Unwound));
        (await SnapshotAsync(id)).Should().Be(new LedgerSnapshot("EUR", 1000, 0, 1000));
    }

    [Fact]
    public async Task Unwind_writes_journal_row()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var reference = NewRef();
        await SuspendOkAsync(id, reference, 300);
        await Engine.UnwindAsync(id, reference);

        var j = await JournalAsync(id);

        j.Should().HaveCount(2);
        j[1].Should().BeEquivalentTo(new { Operation = "Unwind", Amount = 300L, BookedAfter = 1000L, ReservedAfter = 0L });
        j[1].TransactionId.Should().Be(j[0].TransactionId);
    }

    [Fact]
    public async Task Unwind_replay_returns_replayed_and_changes_nothing()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var reference = NewRef();
        await SuspendOkAsync(id, reference, 300);
        await Engine.UnwindAsync(id, reference);

        var r = await Engine.UnwindAsync(id, reference);

        r.Case().Should().BeOfType<Replayed>().Which.Transaction.Should().Be(new Transaction(reference, 300, TransactionStatus.Unwound));
        (await SnapshotAsync(id)).Should().Be(new LedgerSnapshot("EUR", 1000, 0, 1000));
        (await JournalAsync(id)).Should().HaveCount(2);
    }

    [Fact]
    public async Task Unwind_unknown_reference_is_not_found()
    {
        var id = await CreateLedgerAsync();

        (await Engine.UnwindAsync(id, NewRef())).Case().Should().BeOfType<NotFound>();
        (await JournalAsync(id)).Should().BeEmpty();
    }

    [Fact]
    public async Task Unwind_after_commit_is_final_state_conflict()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var reference = NewRef();
        await SuspendOkAsync(id, reference, 300);
        await Engine.CommitAsync(id, reference);

        var r = await Engine.UnwindAsync(id, reference);

        r.Case().Should().BeOfType<Conflict>().Which.Reason.Should().Be(ConflictReason.FinalState);
        (await SnapshotAsync(id)).Should().Be(new LedgerSnapshot("EUR", 700, 0, 700));
        (await JournalAsync(id)).Should().HaveCount(2);
    }

    [Fact]
    public async Task Unwind_unknown_ledger_is_ledger_not_found()
    {
        (await Engine.UnwindAsync(long.MaxValue, NewRef())).Case().Should().BeOfType<LedgerNotFound>();
    }

    [Fact]
    public async Task Unwound_funds_can_be_reserved_again()
    {
        var id = await CreateLedgerAsync(booked: 500);
        var first = NewRef();
        await SuspendOkAsync(id, first, 500);
        (await Engine.SuspenseAsync(id, NewRef(), 1)).Case().Should().BeOfType<Conflict>();

        await Engine.UnwindAsync(id, first);

        (await Engine.SuspenseAsync(id, NewRef(), 500)).Case().Should().BeOfType<Created>();
    }
}
