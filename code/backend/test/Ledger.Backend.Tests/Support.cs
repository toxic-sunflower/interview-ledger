using Ledger.Backend.Core;
using Ledger.Backend.Core.Persistence;
using Ledger.Backend.Domain;
using Microsoft.Extensions.Logging;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Ledger.Backend.Tests;

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder().WithImage("postgres:16-alpine").Build();

    public string ConnectionString => _container.GetConnectionString();
    public NpgsqlDataSource DataSource { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        LedgerMigrator.Migrate(ConnectionString);
        DataSource = NpgsqlDataSource.Create(ConnectionString);
    }

    public async Task DisposeAsync()
    {
        await DataSource.DisposeAsync();
        await _container.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "postgres";
}

public sealed record LogEntry(LogLevel Level, IReadOnlyDictionary<string, object?> State, string Message);

public sealed class CapturingLoggerProvider : ILoggerProvider
{
    private readonly List<LogEntry> _entries = new();

    public IReadOnlyList<LogEntry> Entries
    {
        get { lock (_entries) return _entries.ToList(); }
    }

    public ILogger CreateLogger(string categoryName) => new CapturingLogger(this);
    public void Dispose() { }

    private void Add(LogEntry e) { lock (_entries) _entries.Add(e); }

    private sealed class CapturingLogger(CapturingLoggerProvider owner) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var dict = new Dictionary<string, object?>();
            if (state is IEnumerable<KeyValuePair<string, object?>> kvs)
                foreach (var kv in kvs) dict[kv.Key] = kv.Value;
            owner.Add(new LogEntry(logLevel, dict, formatter(state, exception)));
        }
    }
}

public sealed record JournalRow(long TransactionId, string Operation, long Amount, long BookedAfter, long ReservedAfter);

/// <summary>Base for tests: one shared PostgreSQL container, a fresh ledger per test.</summary>
[Collection(PostgresCollection.Name)]
public abstract class EngineTestBase
{
    protected EngineTestBase(PostgresFixture db)
    {
        Db = db;
        Logs = new CapturingLoggerProvider();
        Engine = CreateEngine(db.DataSource, Logs);
    }

    protected PostgresFixture Db { get; }
    protected CapturingLoggerProvider Logs { get; }
    protected ILedgerEngine Engine { get; }

    protected static ILedgerEngine CreateEngine(NpgsqlDataSource ds, CapturingLoggerProvider? logs = null)
    {
        var factory = LoggerFactory.Create(b => { if (logs is not null) b.AddProvider(logs); });
        return new LedgerEngine(ds, factory.CreateLogger<LedgerEngine>());
    }

    protected static string NewRef() => "ref-" + Guid.NewGuid().ToString("N");

    protected async Task<long> CreateLedgerAsync(long booked = 10_000, long reserved = 0)
    {
        await using var conn = await Db.DataSource.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(
            """
            WITH l AS (INSERT INTO "Ledgers" (currency, created_at, updated_at) VALUES ('EUR', now(), now()) RETURNING id)
            INSERT INTO "LedgerState" (ledger_id, booked, reserved, created_at, updated_at)
            SELECT id, @b, @r, now(), now() FROM l RETURNING ledger_id
            """, conn);
        cmd.Parameters.AddWithValue("b", booked);
        cmd.Parameters.AddWithValue("r", reserved);
        return (long)(await cmd.ExecuteScalarAsync())!;
    }

    protected async Task<T> ScalarAsync<T>(string sql, params (string, object)[] args)
    {
        await using var conn = await Db.DataSource.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        foreach (var (n, v) in args) cmd.Parameters.AddWithValue(n, v);
        return (T)(await cmd.ExecuteScalarAsync())!;
    }

    protected async Task ExecAsync(string sql, params (string, object)[] args)
    {
        await using var conn = await Db.DataSource.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        foreach (var (n, v) in args) cmd.Parameters.AddWithValue(n, v);
        await cmd.ExecuteNonQueryAsync();
    }

    protected async Task<List<JournalRow>> JournalAsync(long ledgerId)
    {
        await using var conn = await Db.DataSource.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(
            """SELECT transaction_id, operation, amount, booked_after, reserved_after FROM "LedgerJournal" WHERE ledger_id = @l ORDER BY id""", conn);
        cmd.Parameters.AddWithValue("l", ledgerId);
        await using var r = await cmd.ExecuteReaderAsync();
        var list = new List<JournalRow>();
        while (await r.ReadAsync())
            list.Add(new JournalRow(r.GetInt64(0), r.GetString(1), r.GetInt64(2), r.GetInt64(3), r.GetInt64(4)));
        return list;
    }

    protected Task<long> TransactionCountAsync(long ledgerId) =>
        ScalarAsync<long>("""SELECT count(*) FROM "LedgerTransactions" WHERE ledger_id = @l""", ("l", ledgerId));

    protected async Task<LedgerSnapshot> SnapshotAsync(long ledgerId, ILedgerEngine? engine = null)
    {
        var r = await (engine ?? Engine).GetLedgerAsync(ledgerId);
        return (LedgerSnapshot)r.Case();
    }

    protected async Task<Transaction> SuspendOkAsync(long ledgerId, string reference, long amount)
    {
        var r = await Engine.SuspenseAsync(ledgerId, reference, amount);
        return ((Created)r.Case()).Transaction;
    }

    /// <summary>INV-6 and the balance identities for one ledger.</summary>
    protected async Task AssertConsistentAsync(long ledgerId)
    {
        var s = await SnapshotAsync(ledgerId);
        var suspenseSum = await ScalarAsync<long>(
            """SELECT COALESCE(SUM(amount), 0)::bigint FROM "LedgerTransactions" WHERE ledger_id = @l AND status = 'Suspense'""", ("l", ledgerId));
        s.ReservedMinor.Should().Be(suspenseSum, "INV-6");
        s.BookedMinor.Should().BeGreaterThanOrEqualTo(0);
        s.ReservedMinor.Should().BeGreaterThanOrEqualTo(0);
        s.AvailableMinor.Should().Be(s.BookedMinor - s.ReservedMinor).And.BeGreaterThanOrEqualTo(0);
    }
}

public static class UnionExtensions
{
    public static object Case(this SuspenseResult r) => r switch
    {
        Created c => c, Replayed p => p, LedgerNotFound n => n, Conflict k => k,
        _ => throw new InvalidOperationException("unexpected union case"),
    };

    public static object Case(this CommitResult r) => r switch
    {
        Done d => d, Replayed p => p, LedgerNotFound n => n, NotFound f => f, Conflict k => k,
        _ => throw new InvalidOperationException("unexpected union case"),
    };

    public static object Case(this UnwindResult r) => r switch
    {
        Done d => d, Replayed p => p, LedgerNotFound n => n, NotFound f => f, Conflict k => k,
        _ => throw new InvalidOperationException("unexpected union case"),
    };

    public static object Case(this LedgerQueryResult r) => r switch
    {
        LedgerSnapshot s => s, LedgerNotFound n => n,
        _ => throw new InvalidOperationException("unexpected union case"),
    };

    public static object Case(this TransactionsQueryResult r) => r switch
    {
        TransactionList l => l, LedgerNotFound n => n,
        _ => throw new InvalidOperationException("unexpected union case"),
    };
}
