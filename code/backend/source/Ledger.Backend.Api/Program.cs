using Ledger.Backend.Api;
using Ledger.Backend.Api.Contracts;
using Ledger.Backend.Api.Errors;
using Ledger.Backend.Api.Validation;
using Ledger.Backend.Core;
using Ledger.Backend.Core.Persistence;
using Npgsql;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .WriteTo.Console());

if (string.IsNullOrEmpty(builder.Configuration["urls"]) && string.IsNullOrEmpty(builder.Configuration["http_ports"]))
    builder.WebHost.UseUrls("http://0.0.0.0:8080");

var connectionString = builder.Configuration.GetConnectionString("Ledger")
    ?? throw new InvalidOperationException("ConnectionStrings:Ledger is not configured");
var ledgerId = builder.Configuration.GetValue<long?>("Ledger:Id") ?? 1;
var allowedOrigins = builder.Configuration.GetSection("Api:AllowedOrigins").Get<string[]>() is { Length: > 0 } configured
    ? configured
    : (builder.Configuration["Api:AllowedOrigins"] ?? "http://localhost:3000")
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

builder.Services.AddApiValidationAndErrors(builder.Configuration);
builder.Services.AddApiSwagger();
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
builder.Services.AddSingleton<ILedgerEngine, LedgerEngine>();
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(allowedOrigins)
    .AllowAnyMethod()
    .AllowAnyHeader()));

var app = builder.Build();

LedgerMigrator.Migrate(connectionString);

app.UseSerilogRequestLogging();
app.UseCors();
app.UseExceptionHandler();
app.UseApiSwagger();

app.MapGet("/health", () => Results.Ok()).ExcludeFromDescription();

var api = app.MapGroup("/api");

api.MapGet("/ledger", async (ILedgerEngine engine, CancellationToken ct) =>
    ResultMapper.Map(await engine.GetLedgerAsync(ledgerId, ct)))
    .WithSummary("Get the ledger balances")
    .Produces<LedgerResponse>()
    .Produces<ErrorResponse>(500, "application/problem+json");

var suspenses = api.MapGroup("/suspenses");

suspenses.MapGet("", async (ILedgerEngine engine, CancellationToken ct) =>
    ResultMapper.Map(await engine.ListTransactionsAsync(ledgerId, ct)))
    .WithSummary("List suspense transactions")
    .Produces<TransactionResponse[]>()
    .Produces<ErrorResponse>(500, "application/problem+json");

suspenses.MapPost("", async (HttpRequest http, RequestValidation validation, ILedgerEngine engine, CancellationToken ct) =>
{
    var input = await validation.ReadCreateAsync(http, ct);
    if (!input.IsValid) return input.Error!;
    var request = input.Value!;
    return ResultMapper.Map(await engine.SuspenseAsync(ledgerId, request.Reference, request.AmountMinor, ct));
})
    .WithSummary("Create a suspense")
    .Accepts<CreateSuspenseRequest>("application/json")
    .Produces<TransactionResponse>(201)
    .Produces<TransactionResponse>(200)
    .Produces<ErrorResponse>(400, "application/problem+json")
    .Produces<ErrorResponse>(409, "application/problem+json")
    .Produces<ErrorResponse>(500, "application/problem+json");

suspenses.MapPost("/{reference}/commit", async (string reference, RequestValidation validation, ILedgerEngine engine, CancellationToken ct) =>
{
    var input = await validation.ValidateReferenceAsync(reference, ct);
    if (!input.IsValid) return input.Error!;
    return ResultMapper.Map(await engine.CommitAsync(ledgerId, input.Value!, ct));
})
    .WithSummary("Commit a suspense")
    .Produces<TransactionResponse>()
    .Produces<ErrorResponse>(400, "application/problem+json")
    .Produces<ErrorResponse>(404, "application/problem+json")
    .Produces<ErrorResponse>(409, "application/problem+json")
    .Produces<ErrorResponse>(500, "application/problem+json");

suspenses.MapPost("/{reference}/unwind", async (string reference, RequestValidation validation, ILedgerEngine engine, CancellationToken ct) =>
{
    var input = await validation.ValidateReferenceAsync(reference, ct);
    if (!input.IsValid) return input.Error!;
    return ResultMapper.Map(await engine.UnwindAsync(ledgerId, input.Value!, ct));
})
    .WithSummary("Unwind a suspense")
    .Produces<TransactionResponse>()
    .Produces<ErrorResponse>(400, "application/problem+json")
    .Produces<ErrorResponse>(404, "application/problem+json")
    .Produces<ErrorResponse>(409, "application/problem+json")
    .Produces<ErrorResponse>(500, "application/problem+json");

app.Run();

public partial class Program;
