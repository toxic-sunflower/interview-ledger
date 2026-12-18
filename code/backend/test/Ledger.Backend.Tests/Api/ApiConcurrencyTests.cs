using System.Net;

namespace Ledger.Backend.Tests.Api;

public sealed class ApiConcurrencyTests(ApiFixture fixture) : ApiTestBase(fixture)
{
    private static Task<T[]> ParallelAsync<T>(int n, Func<int, Task<T>> f) =>
        Task.WhenAll(Enumerable.Range(0, n).Select(i => Task.Run(() => f(i))));

    [Fact]
    public async Task Parallel_creates_with_same_reference_yield_one_201_and_rest_200()
    {
        var rs = await ParallelAsync(20, _ => PostSuspenseAsync(Ref(), 5000));
        rs.Count(r => r.StatusCode == HttpStatusCode.Created).Should().Be(1);
        rs.Count(r => r.StatusCode == HttpStatusCode.OK).Should().Be(19);
        await AssertLedgerAsync(0, 5000);
        (await ListAsync()).Count(t => t.Reference == Ref()).Should().Be(1);
        await AssertConsistentAsync();
    }

    [SeedOnlyFact]
    public async Task Parallel_creates_with_different_references_never_overspend()
    {
        var rs = await ParallelAsync(20, i => PostSuspenseAsync(Ref(i.ToString()), 10000));
        rs.Count(r => r.StatusCode == HttpStatusCode.Created).Should().Be(10);
        var conflicts = rs.Where(r => r.StatusCode == HttpStatusCode.Conflict).ToList();
        conflicts.Count.Should().Be(10);
        foreach (var c in conflicts) await ProblemAsync(c, HttpStatusCode.Conflict, "insufficient_funds");
        (await GetLedgerAsync()).Should().Be(new LedgerDto("EUR", 100000, 100000, 0));
        (await ListAsync()).Count.Should().Be(10);
        await AssertConsistentAsync();
    }

    [Fact]
    public async Task Parallel_commit_and_unwind_on_one_suspense_settle_exactly_once()
    {
        await PostSuspenseAsync(Ref(), 20000);
        var rs = await ParallelAsync(20, i => i % 2 == 0 ? CommitAsync(Ref()) : UnwindAsync(Ref()));
        rs.Should().OnlyContain(r => r.StatusCode == HttpStatusCode.OK || r.StatusCode == HttpStatusCode.Conflict);
        rs.Count(r => r.StatusCode == HttpStatusCode.OK).Should().BeGreaterThanOrEqualTo(1);
        var status = (await ListAsync()).Single(t => t.Reference == Ref()).Status;
        status.Should().BeOneOf("Committed", "Unwound");
        if (status == "Committed") await AssertLedgerAsync(-20000, 0);
        else await AssertLedgerAsync(0, 0);
        await AssertConsistentAsync();
    }

    [Fact]
    public async Task Parallel_commits_on_one_suspense_all_200_and_booked_decreases_once()
    {
        await PostSuspenseAsync(Ref(), 20000);
        var rs = await ParallelAsync(20, _ => CommitAsync(Ref()));
        rs.Should().OnlyContain(r => r.StatusCode == HttpStatusCode.OK);
        await AssertLedgerAsync(-20000, 0);
        await AssertConsistentAsync();
    }

    [Fact]
    public async Task Parallel_unwinds_on_one_suspense_all_200_and_reserved_released_once()
    {
        await PostSuspenseAsync(Ref(), 20000);
        var rs = await ParallelAsync(20, _ => UnwindAsync(Ref()));
        rs.Should().OnlyContain(r => r.StatusCode == HttpStatusCode.OK);
        await AssertLedgerAsync(0, 0);
        await AssertConsistentAsync();
    }

    [Fact]
    public async Task Mixed_parallel_operations_keep_balances_consistent()
    {
        for (var i = 0; i < 10; i++) await PostSuspenseAsync(Ref("s" + i), 1000);
        var rs = await ParallelAsync(40, i => (i % 4) switch
        {
            0 => CommitAsync(Ref("s" + (i / 4))),
            1 => UnwindAsync(Ref("s" + (i / 4))),
            2 => PostSuspenseAsync(Ref("n" + i), 500),
            _ => Client.GetAsync("/api/ledger"),
        });
        rs.Should().OnlyContain(r => (int)r.StatusCode < 500);
        await AssertConsistentAsync();
    }
}
