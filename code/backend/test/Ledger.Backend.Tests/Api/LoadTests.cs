using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using Xunit.Abstractions;

namespace Ledger.Backend.Tests.Api;

[Trait("Category", "Load")]
public sealed class LoadTests(ApiFixture fixture, ITestOutputHelper output) : ApiTestBase(fixture)
{
    private const int Total = 1000;
    private const int Workers = 10;

    private sealed record Sample(string Operation, HttpStatusCode Status, double Seconds);

    [Fact]
    public async Task Thousand_transactions_with_ten_workers_meet_the_performance_targets()
    {
        var samples = new ConcurrentBag<Sample>();
        var committed = new ConcurrentBag<long>();
        var unwound = new ConcurrentBag<long>();

        async Task<HttpResponseMessage> Timed(string op, Func<Task<HttpResponseMessage>> call)
        {
            var sw = Stopwatch.StartNew();
            var r = await call();
            sw.Stop();
            samples.Add(new Sample(op, r.StatusCode, sw.Elapsed.TotalSeconds));
            return r;
        }

        var total = Stopwatch.StartNew();
        await Task.WhenAll(Enumerable.Range(0, Workers).Select(w => Task.Run(async () =>
        {
            for (var i = w; i < Total; i += Workers)
            {
                var reference = Ref($"load-{i}");
                using var created = await Timed("create", () => PostSuspenseAsync(reference, 1));
                created.StatusCode.Should().Be(HttpStatusCode.Created, $"create {reference}");

                if (i % 5 == 0) using (await Timed("ledger", () => Client.GetAsync("/api/ledger"))) { }
                if (i % 25 == 0) using (await Timed("list", () => Client.GetAsync("/api/suspenses"))) { }

                // Share of the created transactions: 30% committed, 20% unwound, 50% stay in Suspense.
                if (i % 10 < 3)
                {
                    using var r = await Timed("commit", () => CommitAsync(reference));
                    if (r.IsSuccessStatusCode) committed.Add(1);
                }
                else if (i % 10 < 5)
                {
                    using var r = await Timed("unwind", () => UnwindAsync(reference));
                    if (r.IsSuccessStatusCode) unwound.Add(1);
                }
            }
        })));
        total.Stop();

        var all = samples.ToArray();
        var seconds = all.Select(s => s.Seconds).Order().ToArray();
        var p50 = Percentile(seconds, 0.50);
        var p95 = Percentile(seconds, 0.95);
        output.WriteLine(
            $"Load: requests={all.Length} total={total.Elapsed.TotalSeconds:F2}s rps={all.Length / total.Elapsed.TotalSeconds:F1} " +
            $"p50={p50 * 1000:F1}ms p95={p95 * 1000:F1}ms max={seconds[^1] * 1000:F1}ms");
        foreach (var g in all.GroupBy(s => s.Operation).OrderBy(g => g.Key))
            output.WriteLine($"  {g.Key}: n={g.Count()} p95={Percentile(g.Select(s => s.Seconds).Order().ToArray(), 0.95) * 1000:F1}ms");

        all.Where(s => (int)s.Status >= 500).Should().BeEmpty("no request may fail with 5xx");
        all.Where(s => s.Operation is "commit" or "unwind" or "ledger" or "list" && s.Status != HttpStatusCode.OK)
            .Should().BeEmpty("every commit, unwind and read of this run succeeds");
        p95.Should().BeLessThan(5, "NFR-02: 95th percentile below 5 seconds");
        total.Elapsed.TotalSeconds.Should().BeLessThan(120, "the whole run finishes within 120 seconds");

        var mine = (await ListAsync()).Where(t => t.Reference.StartsWith(Prefix)).ToList();
        mine.Should().HaveCount(Total);
        mine.Select(t => t.Reference).Distinct().Should().HaveCount(Total);
        mine.Count(t => t.Status == "Committed").Should().Be(committed.Count);
        mine.Count(t => t.Status == "Unwound").Should().Be(unwound.Count);
        mine.Count(t => t.Status == "Suspense").Should().Be(Total - committed.Count - unwound.Count);

        // Every transaction has amountMinor 1.
        await AssertLedgerAsync(bookedDelta: -committed.Count, reservedDelta: Total - committed.Count - unwound.Count);
        await AssertConsistentAsync();
    }

    private static double Percentile(double[] sorted, double p) =>
        sorted[Math.Min(sorted.Length - 1, (int)Math.Ceiling(p * sorted.Length) - 1)];
}
