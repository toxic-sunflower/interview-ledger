using System.Net;

namespace Ledger.Backend.Tests.Api;

public sealed class RobustnessTests(ApiFixture fixture) : ApiTestBase(fixture)
{
    private const string Origin = "http://localhost:3000";

    private async Task<List<HttpResponseMessage>> ErrorResponsesAsync()
    {
        await PostSuspenseAsync(Ref("a"), 100);
        await PostSuspenseAsync(Ref("done"), 100);
        await CommitAsync(Ref("done"));
        var list = new List<HttpResponseMessage>
        {
            await Client.PostAsync("/api/suspenses", JsonBody("{")),
            await Client.PostAsync("/api/suspenses", JsonBody(Create(" ", 5))),
            await CommitAsync(Ref("missing")),
            await PostSuspenseAsync(Ref("a"), 101),
            await UnwindAsync(Ref("done")),
            await PostSuspenseAsync(Ref("big"), 999_999_999),
        };
        return list;
    }

    [Fact]
    public async Task Error_bodies_leak_no_internal_details()
    {
        var responses = await ErrorResponsesAsync();
        responses.Select(r => (int)r.StatusCode).Should().Contain([400, 404, 409]);
        foreach (var r in responses)
        {
            var text = await r.Content.ReadAsStringAsync();
            foreach (var f in Forbidden) text.Should().NotContain(f, $"{(int)r.StatusCode} body: {text}");
        }
    }

    [Fact]
    public async Task Unknown_route_is_404()
    {
        (await Client.GetAsync("/api/nothing")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client.GetAsync("/api/suspenses/x/y/z")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("PUT", "/api/ledger")]
    [InlineData("DELETE", "/api/ledger")]
    [InlineData("POST", "/api/ledger")]
    [InlineData("PUT", "/api/suspenses")]
    [InlineData("DELETE", "/api/suspenses")]
    [InlineData("GET", "/api/suspenses/x/commit")]
    [InlineData("PUT", "/api/suspenses/x/unwind")]
    public async Task Unsupported_method_is_405(string method, string path)
    {
        var r = await Client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path));
        r.StatusCode.Should().Be(HttpStatusCode.MethodNotAllowed);
        await AssertLedgerUnchangedAsync();
    }

    [Fact]
    public async Task Error_responses_carry_cors_header_for_allowed_origin()
    {
        foreach (var factory in new Func<HttpRequestMessage>[]
        {
            () => Raw(HttpMethod.Post, "/api/suspenses", "{"),
            () => Raw(HttpMethod.Post, $"/api/suspenses/{Uri.EscapeDataString(Ref("missing"))}/commit", null),
        })
        {
            var req = factory();
            req.Headers.Add("Origin", Origin);
            var r = await Client.SendAsync(req);
            ((int)r.StatusCode).Should().BeOneOf(400, 404);
            r.Headers.GetValues("Access-Control-Allow-Origin").Should().Contain(Origin);
        }

        await PostSuspenseAsync(Ref("c"), 100);
        var conflict = Raw(HttpMethod.Post, "/api/suspenses", Create(Ref("c"), 101));
        conflict.Headers.Add("Origin", Origin);
        var rc = await Client.SendAsync(conflict);
        rc.StatusCode.Should().Be(HttpStatusCode.Conflict);
        rc.Headers.GetValues("Access-Control-Allow-Origin").Should().Contain(Origin);
    }

    [Fact]
    public async Task Preflight_request_for_allowed_origin_is_answered()
    {
        var req = new HttpRequestMessage(HttpMethod.Options, "/api/suspenses");
        req.Headers.Add("Origin", Origin);
        req.Headers.Add("Access-Control-Request-Method", "POST");
        req.Headers.Add("Access-Control-Request-Headers", "content-type");
        var r = await Client.SendAsync(req);
        ((int)r.StatusCode).Should().BeInRange(200, 204);
        r.Headers.GetValues("Access-Control-Allow-Origin").Should().Contain(Origin);
    }

    [Fact]
    public async Task Health_returns_200()
    {
        var r = await Client.GetAsync("/health");
        r.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [SeedOnlyFact]
    public async Task Health_is_not_written_to_the_request_log_but_api_requests_are()
    {
        var original = Console.Out;
        var captured = new StringWriter();
        Console.SetOut(captured);
        try
        {
            await using var factory = ApiFixture.NewFactory(Fixture.ConnectionString);
            using var client = factory.CreateClient();
            (await client.GetAsync("/health")).StatusCode.Should().Be(HttpStatusCode.OK);
            (await client.GetAsync("/api/ledger")).StatusCode.Should().Be(HttpStatusCode.OK);
            (await client.GetAsync("/health")).StatusCode.Should().Be(HttpStatusCode.OK);
            await Task.Delay(500);
        }
        finally { Console.SetOut(original); }

        var log = captured.ToString();
        log.Should().Contain("/api/ledger");
        log.Should().NotContain("/health");
    }

    [SeedOnlyFact]
    public async Task Data_survives_application_restart()
    {
        await PostSuspenseAsync(Ref("a"), 3000);
        await PostSuspenseAsync(Ref("b"), 2000);
        await CommitAsync(Ref("b"));
        var ledger = await GetLedgerAsync();
        var list = await ListAsync();

        await using var restarted = ApiFixture.NewFactory(Fixture.ConnectionString);
        using var client = restarted.CreateClient();
        var ledgerAfter = await client.GetFromJsonAsync<LedgerDto>("/api/ledger", Json);
        var listAfter = await client.GetFromJsonAsync<List<TxDto>>("/api/suspenses", Json);
        ledgerAfter.Should().Be(ledger);
        listAfter.Should().BeEquivalentTo(list, o => o.WithStrictOrdering());
    }

    [SeedOnlyFact]
    public async Task Database_outage_gives_500_internal_error_and_service_recovers()
    {
        (await Client.GetAsync("/api/ledger")).StatusCode.Should().Be(HttpStatusCode.OK);

        await Fixture.StopDatabaseAsync();
        try
        {
            var req = new HttpRequestMessage(HttpMethod.Get, "/api/ledger");
            req.Headers.Add("Origin", Origin);
            var down = await Client.SendAsync(req);
            var root = await ProblemAsync(down, HttpStatusCode.InternalServerError, "internal_error");
            root.GetProperty("title").GetString().Should().Be("Internal error");
            down.Headers.GetValues("Access-Control-Allow-Origin").Should().Contain(Origin);
            (await PostSuspenseAsync(Ref(), 100)).StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        }
        finally { await Fixture.StartDatabaseAsync(); }

        var allOk = false;
        for (var i = 0; i < 30 && !allOk; i++)
        {
            var rs = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Client.GetAsync("/api/ledger")));
            allOk = rs.All(r => r.StatusCode == HttpStatusCode.OK);
            if (!allOk) await Task.Delay(1000);
        }
        allOk.Should().BeTrue("the service answers normally after the database returns");
        (await PostSuspenseAsync(Ref(), 100)).StatusCode.Should().Be(HttpStatusCode.Created);
    }
}
