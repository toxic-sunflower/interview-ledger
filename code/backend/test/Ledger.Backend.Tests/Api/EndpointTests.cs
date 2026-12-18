using System.Net;

namespace Ledger.Backend.Tests.Api;

public sealed class EndpointTests(ApiFixture fixture) : ApiTestBase(fixture)
{
    [SeedOnlyFact]
    public async Task Fresh_ledger_is_exactly_the_initial_object()
    {
        var r = await Client.GetAsync("/api/ledger");
        r.StatusCode.Should().Be(HttpStatusCode.OK);
        (await r.Content.ReadAsStringAsync()).Should()
            .Be("""{"currency":"EUR","bookedMinor":100000,"reservedMinor":0,"availableMinor":100000}""");
    }

    [Fact]
    public async Task Create_returns_201_and_transaction_object()
    {
        var r = await PostSuspenseAsync(Ref(), 20000);
        r.StatusCode.Should().Be(HttpStatusCode.Created);
        (await ReadTxAsync(r)).Should().Be(new TxDto(Ref(), 20000, "Suspense"));
    }

    [Fact]
    public async Task Replay_with_same_reference_and_amount_returns_200_and_reserves_once()
    {
        (await PostSuspenseAsync(Ref(), 20000)).StatusCode.Should().Be(HttpStatusCode.Created);
        var r = await PostSuspenseAsync(Ref(), 20000);
        r.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadTxAsync(r)).Should().Be(new TxDto(Ref(), 20000, "Suspense"));
        await AssertLedgerAsync(0, 20000);
        (await ListAsync()).Count(t => t.Reference == Ref()).Should().Be(1);
    }

    [Fact]
    public async Task Replay_of_committed_transaction_returns_200()
    {
        await PostSuspenseAsync(Ref(), 20000);
        (await CommitAsync(Ref())).StatusCode.Should().Be(HttpStatusCode.OK);
        var r = await PostSuspenseAsync(Ref(), 20000);
        r.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadTxAsync(r)).Status.Should().Be("Committed");
        await AssertLedgerAsync(-20000, 0);
    }

    [Fact]
    public async Task Replay_of_unwound_transaction_returns_200()
    {
        await PostSuspenseAsync(Ref(), 20000);
        (await UnwindAsync(Ref())).StatusCode.Should().Be(HttpStatusCode.OK);
        var r = await PostSuspenseAsync(Ref(), 20000);
        r.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadTxAsync(r)).Status.Should().Be("Unwound");
        await AssertLedgerAsync(0, 0);
    }

    [Fact]
    public async Task Same_reference_with_different_amount_is_409_reference_conflict()
    {
        await PostSuspenseAsync(Ref(), 20000);
        var r = await PostSuspenseAsync(Ref(), 20001);
        await ProblemAsync(r, HttpStatusCode.Conflict, "reference_conflict");
        await AssertLedgerAsync(0, 20000);
        (await ListAsync()).Single(t => t.Reference == Ref()).AmountMinor.Should().Be(20000);
    }

    [SeedOnlyTheory]
    [InlineData(100001)]
    [InlineData(150000)]
    [InlineData(999999999)]
    public async Task Amount_above_available_is_409_insufficient_funds_and_creates_nothing(long amount)
    {
        var r = await PostSuspenseAsync(Ref(), amount);
        await ProblemAsync(r, HttpStatusCode.Conflict, "insufficient_funds");
        await AssertLedgerUnchangedAsync();
        (await ListAsync()).Should().NotContain(t => t.Reference == Ref());
    }

    [Fact]
    public async Task Amount_equal_to_available_is_accepted()
    {
        var r = await PostSuspenseAsync(Ref(), Baseline.AvailableMinor);
        r.StatusCode.Should().Be(HttpStatusCode.Created);
        (await GetLedgerAsync()).AvailableMinor.Should().Be(0);
    }

    [Fact]
    public async Task List_returns_all_created_transactions_with_fields()
    {
        await PostSuspenseAsync(Ref("a"), 100);
        await PostSuspenseAsync(Ref("b"), 200);
        await PostSuspenseAsync(Ref("c"), 300);
        await CommitAsync(Ref("b"));
        await UnwindAsync(Ref("c"));
        var mine = (await ListAsync()).Where(t => t.Reference.StartsWith(Prefix)).ToList();
        mine.Should().BeEquivalentTo(new[]
        {
            new TxDto(Ref("a"), 100, "Suspense"),
            new TxDto(Ref("b"), 200, "Committed"),
            new TxDto(Ref("c"), 300, "Unwound"),
        });
    }

    [SeedOnlyFact]
    public async Task List_is_empty_on_fresh_ledger()
    {
        var r = await Client.GetAsync("/api/suspenses");
        r.StatusCode.Should().Be(HttpStatusCode.OK);
        (await r.Content.ReadAsStringAsync()).Should().Be("[]");
    }

    [Fact]
    public async Task Commit_returns_200_and_replay_returns_200()
    {
        await PostSuspenseAsync(Ref(), 20000);
        var r = await CommitAsync(Ref());
        r.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadTxAsync(r)).Should().Be(new TxDto(Ref(), 20000, "Committed"));
        var again = await CommitAsync(Ref());
        again.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadTxAsync(again)).Status.Should().Be("Committed");
        await AssertLedgerAsync(-20000, 0);
    }

    [Fact]
    public async Task Unwind_returns_200_and_replay_returns_200()
    {
        await PostSuspenseAsync(Ref(), 20000);
        var r = await UnwindAsync(Ref());
        r.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadTxAsync(r)).Should().Be(new TxDto(Ref(), 20000, "Unwound"));
        var again = await UnwindAsync(Ref());
        again.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadTxAsync(again)).Status.Should().Be("Unwound");
        await AssertLedgerAsync(0, 0);
    }

    [Fact]
    public async Task Commit_and_unwind_of_unknown_reference_are_404()
    {
        await ProblemAsync(await CommitAsync(Ref("none")), HttpStatusCode.NotFound, "not_found");
        await ProblemAsync(await UnwindAsync(Ref("none")), HttpStatusCode.NotFound, "not_found");
        await AssertLedgerUnchangedAsync();
    }

    [Fact]
    public async Task Commit_after_unwind_is_409_final_state_conflict()
    {
        await PostSuspenseAsync(Ref(), 20000);
        await UnwindAsync(Ref());
        await ProblemAsync(await CommitAsync(Ref()), HttpStatusCode.Conflict, "final_state_conflict");
        await AssertLedgerAsync(0, 0);
        (await ListAsync()).Single(t => t.Reference == Ref()).Status.Should().Be("Unwound");
    }

    [Fact]
    public async Task Unwind_after_commit_is_409_final_state_conflict()
    {
        await PostSuspenseAsync(Ref(), 20000);
        await CommitAsync(Ref());
        await ProblemAsync(await UnwindAsync(Ref()), HttpStatusCode.Conflict, "final_state_conflict");
        await AssertLedgerAsync(-20000, 0);
        (await ListAsync()).Single(t => t.Reference == Ref()).Status.Should().Be("Committed");
    }

    [Fact]
    public async Task Brd_example_reserve_then_unwind()
    {
        await PostSuspenseAsync(Ref(), 20000);
        var l = await GetLedgerAsync();
        (l.BookedMinor, l.ReservedMinor, l.AvailableMinor).Should().Be(
            (Baseline.BookedMinor, Baseline.ReservedMinor + 20000, Baseline.AvailableMinor - 20000));
        await UnwindAsync(Ref());
        (await GetLedgerAsync()).Should().Be(Baseline);
    }

    [Fact]
    public async Task Brd_example_reserve_then_commit()
    {
        await PostSuspenseAsync(Ref(), 20000);
        await CommitAsync(Ref());
        var l = await GetLedgerAsync();
        (l.BookedMinor, l.ReservedMinor, l.AvailableMinor).Should().Be(
            (Baseline.BookedMinor - 20000, Baseline.ReservedMinor, Baseline.AvailableMinor - 20000));
    }

    [SeedOnlyFact]
    public async Task Brd_example_exact_numbers()
    {
        await PostSuspenseAsync(Ref(), 20000);
        (await GetLedgerAsync()).Should().Be(new LedgerDto("EUR", 100000, 20000, 80000));
        await UnwindAsync(Ref());
        (await GetLedgerAsync()).Should().Be(new LedgerDto("EUR", 100000, 0, 100000));
        await PostSuspenseAsync(Ref("2"), 20000);
        await CommitAsync(Ref("2"));
        (await GetLedgerAsync()).Should().Be(new LedgerDto("EUR", 80000, 0, 80000));
    }

    [Fact]
    public async Task Status_values_are_exact_strings_in_json()
    {
        await PostSuspenseAsync(Ref("a"), 1);
        await PostSuspenseAsync(Ref("b"), 1);
        await PostSuspenseAsync(Ref("c"), 1);
        await CommitAsync(Ref("b"));
        await UnwindAsync(Ref("c"));
        var raw = await (await Client.GetAsync("/api/suspenses")).Content.ReadAsStringAsync();
        raw.Should().Contain("\"status\":\"Suspense\"").And.Contain("\"status\":\"Committed\"").And.Contain("\"status\":\"Unwound\"");
    }

    [Fact]
    public async Task Reference_with_special_characters_round_trips()
    {
        var reference = Ref("a b-ü");
        (await PostSuspenseAsync(reference, 5)).StatusCode.Should().Be(HttpStatusCode.Created);
        (await ReadTxAsync(await CommitAsync(reference))).Should().Be(new TxDto(reference, 5, "Committed"));
    }
}
