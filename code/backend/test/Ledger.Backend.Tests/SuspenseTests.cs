using Ledger.Backend.Domain;

namespace Ledger.Backend.Tests;

public sealed class SuspenseTests(PostgresFixture db) : EngineTestBase(db)
{
    [Fact]
    public async Task Creates_transaction_and_reserves_funds()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var reference = NewRef();

        var r = await Engine.SuspenseAsync(id, reference, 300);

        r.Case().Should().BeOfType<Created>().Which.Transaction
            .Should().Be(new Transaction(reference, 300, TransactionStatus.Suspense));
        var s = await SnapshotAsync(id);
        s.Should().Be(new LedgerSnapshot("EUR", 1000, 300, 700));
    }

    [Fact]
    public async Task Writes_one_journal_row_with_balances_after()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        await SuspendOkAsync(id, NewRef(), 300);

        var j = await JournalAsync(id);

        j.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new { Operation = "Suspense", Amount = 300L, BookedAfter = 1000L, ReservedAfter = 300L });
    }

    [Fact]
    public async Task Amount_equal_to_available_is_accepted()
    {
        var id = await CreateLedgerAsync(booked: 1000, reserved: 400);

        var r = await Engine.SuspenseAsync(id, NewRef(), 600);

        r.Case().Should().BeOfType<Created>();
        (await SnapshotAsync(id)).AvailableMinor.Should().Be(0);
    }

    [Fact]
    public async Task Replay_with_same_amount_returns_replayed_and_changes_nothing()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var reference = NewRef();
        await SuspendOkAsync(id, reference, 300);

        var r = await Engine.SuspenseAsync(id, reference, 300);

        r.Case().Should().BeOfType<Replayed>().Which.Transaction
            .Should().Be(new Transaction(reference, 300, TransactionStatus.Suspense));
        (await SnapshotAsync(id)).ReservedMinor.Should().Be(300);
        (await JournalAsync(id)).Should().HaveCount(1);
        (await TransactionCountAsync(id)).Should().Be(1);
    }

    [Fact]
    public async Task Replay_of_committed_transaction_returns_its_current_status()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var reference = NewRef();
        await SuspendOkAsync(id, reference, 300);
        await Engine.CommitAsync(id, reference);

        var r = await Engine.SuspenseAsync(id, reference, 300);

        r.Case().Should().BeOfType<Replayed>().Which.Transaction.Should().Be(new Transaction(reference, 300, TransactionStatus.Committed));
        (await SnapshotAsync(id)).Should().Be(new LedgerSnapshot("EUR", 700, 0, 700));
    }

    [Fact]
    public async Task Replay_of_unwound_transaction_returns_its_current_status()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var reference = NewRef();
        await SuspendOkAsync(id, reference, 300);
        await Engine.UnwindAsync(id, reference);

        var r = await Engine.SuspenseAsync(id, reference, 300);

        r.Case().Should().BeOfType<Replayed>().Which.Transaction.Should().Be(new Transaction(reference, 300, TransactionStatus.Unwound));
        (await SnapshotAsync(id)).Should().Be(new LedgerSnapshot("EUR", 1000, 0, 1000));
    }

    [Fact]
    public async Task Reference_reuse_with_different_amount_is_conflict()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var reference = NewRef();
        await SuspendOkAsync(id, reference, 300);

        var r = await Engine.SuspenseAsync(id, reference, 301);

        r.Case().Should().BeOfType<Conflict>().Which.Reason.Should().Be(ConflictReason.ReferenceReuse);
        (await SnapshotAsync(id)).ReservedMinor.Should().Be(300);
        (await JournalAsync(id)).Should().HaveCount(1);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Reference_reuse_with_different_amount_is_conflict_in_final_status(bool commit)
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var reference = NewRef();
        await SuspendOkAsync(id, reference, 300);
        if (commit) await Engine.CommitAsync(id, reference); else await Engine.UnwindAsync(id, reference);
        var before = await JournalAsync(id);

        var r = await Engine.SuspenseAsync(id, reference, 301);

        r.Case().Should().BeOfType<Conflict>().Which.Reason.Should().Be(ConflictReason.ReferenceReuse);
        (await JournalAsync(id)).Should().Equal(before);
        (await SnapshotAsync(id)).Should().Be(commit ? new LedgerSnapshot("EUR", 700, 0, 700) : new LedgerSnapshot("EUR", 1000, 0, 1000));
    }

    [Fact]
    public async Task Reference_reuse_is_checked_before_funds()
    {
        var id = await CreateLedgerAsync(booked: 1000);
        var reference = NewRef();
        await SuspendOkAsync(id, reference, 300);

        var r = await Engine.SuspenseAsync(id, reference, 5000);

        r.Case().Should().BeOfType<Conflict>().Which.Reason.Should().Be(ConflictReason.ReferenceReuse);
    }

    [Fact]
    public async Task Insufficient_funds_is_conflict_and_leaves_no_trace()
    {
        var id = await CreateLedgerAsync(booked: 1000, reserved: 400);
        var reference = NewRef();

        var r = await Engine.SuspenseAsync(id, reference, 601);

        r.Case().Should().BeOfType<Conflict>().Which.Reason.Should().Be(ConflictReason.InsufficientFunds);
        (await SnapshotAsync(id)).Should().Be(new LedgerSnapshot("EUR", 1000, 400, 600));
        (await TransactionCountAsync(id)).Should().Be(0);
        (await JournalAsync(id)).Should().BeEmpty();
    }

    [Fact]
    public async Task Rejected_reference_can_be_used_again_after_funds_appear()
    {
        var id = await CreateLedgerAsync(booked: 100);
        var reference = NewRef();
        (await Engine.SuspenseAsync(id, reference, 500)).Case().Should().BeOfType<Conflict>();
        await ExecAsync("""UPDATE "LedgerState" SET booked = 1000 WHERE ledger_id = @l""", ("l", id));

        var r = await Engine.SuspenseAsync(id, reference, 500);

        r.Case().Should().BeOfType<Created>();
    }

    [Fact]
    public async Task Unknown_ledger_returns_ledger_not_found()
    {
        var r = await Engine.SuspenseAsync(long.MaxValue, NewRef(), 10);

        r.Case().Should().BeOfType<LedgerNotFound>();
    }

    [Fact]
    public async Task Same_reference_in_different_ledgers_is_independent()
    {
        var a = await CreateLedgerAsync(booked: 1000);
        var b = await CreateLedgerAsync(booked: 1000);
        var reference = NewRef();

        (await Engine.SuspenseAsync(a, reference, 100)).Case().Should().BeOfType<Created>();
        (await Engine.SuspenseAsync(b, reference, 200)).Case().Should().BeOfType<Created>();

        (await SnapshotAsync(a)).ReservedMinor.Should().Be(100);
        (await SnapshotAsync(b)).ReservedMinor.Should().Be(200);
    }

    [Fact]
    public async Task Large_amounts_keep_exact_integer_arithmetic()
    {
        var id = await CreateLedgerAsync(booked: long.MaxValue / 2);

        var r = await Engine.SuspenseAsync(id, NewRef(), long.MaxValue / 2 - 1);

        r.Case().Should().BeOfType<Created>();
        (await SnapshotAsync(id)).AvailableMinor.Should().Be(1);
    }

    [Fact]
    public async Task Ledger_without_state_row_is_a_data_error_not_insufficient_funds()
    {
        var id = await ScalarAsync<long>(
            """INSERT INTO "Ledgers" (currency, created_at, updated_at) VALUES ('EUR', now(), now()) RETURNING id""");

        var act = () => Engine.SuspenseAsync(id, NewRef(), 10);

        await act.Should().ThrowAsync<InvalidOperationException>();
        (await TransactionCountAsync(id)).Should().Be(0);
    }
}
