using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Ledger.Backend.Tests.Api;

public sealed record LedgerDto(string Currency, long BookedMinor, long ReservedMinor, long AvailableMinor);
public sealed record TxDto(string Reference, long AmountMinor, string Status);

/// <summary>Fact that is skipped when tests run against an external API (LEDGER_API_URL).</summary>
public sealed class SeedOnlyFactAttribute : FactAttribute
{
    public SeedOnlyFactAttribute()
    {
        if (ApiFixture.ExternalUrl is not null) Skip = "LEDGER_API_URL is set: the database is not controlled by the test";
    }
}

public sealed class SeedOnlyTheoryAttribute : TheoryAttribute
{
    public SeedOnlyTheoryAttribute()
    {
        if (ApiFixture.ExternalUrl is not null) Skip = "LEDGER_API_URL is set: the database is not controlled by the test";
    }
}

public sealed class ApiFixture : IAsyncLifetime
{
    public static readonly string? ExternalUrl =
        string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("LEDGER_API_URL"))
            ? null
            : Environment.GetEnvironmentVariable("LEDGER_API_URL");

    private PostgreSqlContainer? _container;
    private WebApplicationFactory<Program>? _factory;

    public NpgsqlDataSource? DataSource { get; private set; }
    public string ConnectionString => _container!.GetConnectionString();

    public async Task InitializeAsync()
    {
        if (ExternalUrl is not null) return;
        _container = new PostgreSqlBuilder().WithImage("postgres:16-alpine").WithPortBinding(FreeTcpPort(), 5432).Build();
        await _container.StartAsync();
        DataSource = NpgsqlDataSource.Create(ConnectionString);
        _factory = NewFactory(ConnectionString);
        _factory.CreateClient().Dispose(); // starts the host, applies the migrations
    }

    public async Task DisposeAsync()
    {
        if (_factory is not null) await _factory.DisposeAsync();
        if (DataSource is not null) await DataSource.DisposeAsync();
        if (_container is not null) await _container.DisposeAsync();
    }

    public static WebApplicationFactory<Program> NewFactory(string connectionString, Action<Microsoft.AspNetCore.Hosting.IWebHostBuilder>? configure = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:Ledger", connectionString);
            b.UseSetting("Ledger:Id", "1");
            configure?.Invoke(b);
        });

    public WebApplicationFactory<Program> Factory => _factory!;


    public Task StopDatabaseAsync() => _container!.StopAsync();
    public async Task StartDatabaseAsync()
    {
        await _container!.StartAsync();
        DataSource!.Clear();
        NpgsqlConnection.ClearAllPools();
    }

    public HttpClient CreateClient() =>
        ExternalUrl is not null
            ? new HttpClient { BaseAddress = new Uri(ExternalUrl.TrimEnd('/') + "/") }
            : _factory!.CreateClient();

    public Task ResetAsync() => ResetAsync(DataSource!);

    public static async Task ResetAsync(NpgsqlDataSource ds)
    {
        await using var conn = await ds.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(
            """
            TRUNCATE TABLE "LedgerJournal", "LedgerTransactions", "LedgerState", "Ledgers" RESTART IDENTITY CASCADE;
            INSERT INTO "Ledgers" (currency, created_at, updated_at) VALUES ('EUR', now(), now());
            INSERT INTO "LedgerState" (ledger_id, booked, reserved, created_at, updated_at) VALUES (1, 100000, 0, now(), now());
            """, conn);
        await cmd.ExecuteNonQueryAsync();
    }

    public static int FreeTcpPort()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        var port = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return port;
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "api";
}

/// <summary>Base for API tests: shared fixture, database reset before every test, baseline balances.</summary>
[Collection(ApiCollection.Name)]
public abstract class ApiTestBase : IAsyncLifetime
{
    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    protected static readonly string[] Forbidden =
        ["Exception", "Npgsql", "at Ledger.", "SELECT", "INSERT", "UPDATE", "Host=", "Password=", "Username="];

    protected ApiTestBase(ApiFixture fixture) { Fixture = fixture; }

    protected ApiFixture Fixture { get; }
    protected HttpClient Client { get; private set; } = null!;
    protected LedgerDto Baseline { get; private set; } = null!;
    protected string Prefix { get; } = "t" + Guid.NewGuid().ToString("N")[..12] + "-";
    protected bool External => ApiFixture.ExternalUrl is not null;

    public virtual async Task InitializeAsync()
    {
        if (!External) await Fixture.ResetAsync();
        Client = Fixture.CreateClient();
        Baseline = await GetLedgerAsync();
    }

    public virtual Task DisposeAsync()
    {
        Client.Dispose();
        return Task.CompletedTask;
    }

    protected string Ref(string name = "r") => Prefix + name;

    protected static StringContent JsonBody(string json) => new(json, Encoding.UTF8, "application/json");

    protected static string Create(string reference, long amount) =>
        JsonSerializer.Serialize(new { reference, amountMinor = amount });

    protected Task<HttpResponseMessage> PostSuspenseAsync(string reference, long amount) =>
        Client.PostAsync("/api/suspenses", JsonBody(Create(reference, amount)));

    protected Task<HttpResponseMessage> CommitAsync(string reference) =>
        Client.PostAsync($"/api/suspenses/{Uri.EscapeDataString(reference)}/commit", null);

    protected Task<HttpResponseMessage> UnwindAsync(string reference) =>
        Client.PostAsync($"/api/suspenses/{Uri.EscapeDataString(reference)}/unwind", null);

    protected async Task<LedgerDto> GetLedgerAsync()
    {
        var r = await Client.GetAsync("/api/ledger");
        r.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await r.Content.ReadFromJsonAsync<LedgerDto>(Json))!;
    }

    protected async Task<List<TxDto>> ListAsync()
    {
        var r = await Client.GetAsync("/api/suspenses");
        r.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await r.Content.ReadFromJsonAsync<List<TxDto>>(Json))!;
    }

    protected async Task<TxDto> ReadTxAsync(HttpResponseMessage r) => (await r.Content.ReadFromJsonAsync<TxDto>(Json))!;

    protected async Task AssertLedgerUnchangedAsync()
    {
        var l = await GetLedgerAsync();
        l.Should().Be(Baseline);
    }

    /// <summary>Asserts balances as deltas from the baseline.</summary>
    protected async Task AssertLedgerAsync(long bookedDelta, long reservedDelta)
    {
        var l = await GetLedgerAsync();
        l.Currency.Should().Be("EUR");
        l.BookedMinor.Should().Be(Baseline.BookedMinor + bookedDelta);
        l.ReservedMinor.Should().Be(Baseline.ReservedMinor + reservedDelta);
        l.AvailableMinor.Should().Be(l.BookedMinor - l.ReservedMinor);
    }

    /// <summary>Reserved equals the baseline plus the Suspense amounts of this test; nothing is negative.</summary>
    protected async Task AssertConsistentAsync()
    {
        var l = await GetLedgerAsync();
        var mine = (await ListAsync()).Where(t => t.Reference.StartsWith(Prefix)).ToList();
        l.ReservedMinor.Should().Be(Baseline.ReservedMinor + mine.Where(t => t.Status == "Suspense").Sum(t => t.AmountMinor));
        l.BookedMinor.Should().Be(Baseline.BookedMinor - mine.Where(t => t.Status == "Committed").Sum(t => t.AmountMinor));
        l.AvailableMinor.Should().Be(l.BookedMinor - l.ReservedMinor);
        l.BookedMinor.Should().BeGreaterThanOrEqualTo(0);
        l.ReservedMinor.Should().BeGreaterThanOrEqualTo(0);
        l.AvailableMinor.Should().BeGreaterThanOrEqualTo(0);
    }

    protected static async Task<JsonElement> ProblemAsync(HttpResponseMessage r, HttpStatusCode status, string code)
    {
        r.StatusCode.Should().Be(status);
        r.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        var text = await r.Content.ReadAsStringAsync();
        foreach (var f in Forbidden) text.Should().NotContain(f);
        var root = JsonDocument.Parse(text).RootElement.Clone();
        root.GetProperty("code").GetString().Should().Be(code);
        root.GetProperty("status").GetInt32().Should().Be((int)status);
        root.TryGetProperty("traceId", out var trace).Should().BeTrue();
        trace.GetString().Should().NotBeNullOrEmpty();
        return root;
    }

    protected static async Task<JsonElement> InvalidAsync(HttpResponseMessage r, string? errorField)
    {
        var root = await ProblemAsync(r, HttpStatusCode.BadRequest, "invalid_request");
        if (errorField is null)
            root.TryGetProperty("errors", out _).Should().BeFalse("an unparsable body has no field errors");
        else
        {
            root.TryGetProperty("errors", out var errors).Should().BeTrue();
            errors.TryGetProperty(errorField, out var msgs).Should().BeTrue($"errors must name '{errorField}'");
            msgs.ValueKind.Should().Be(JsonValueKind.Array);
            msgs.GetArrayLength().Should().BeGreaterThan(0);
        }
        return root;
    }

    protected static HttpRequestMessage Raw(HttpMethod method, string path, string? body, string? contentType = "application/json")
    {
        var req = new HttpRequestMessage(method, path);
        if (body is not null)
        {
            req.Content = new StringContent(body, Encoding.UTF8);
            req.Content.Headers.ContentType = contentType is null ? null : new MediaTypeHeaderValue(contentType);
        }
        return req;
    }
}
