using System.Net;
using System.Text;

namespace Ledger.Backend.Tests.Api;

public sealed class ValidationTests(ApiFixture fixture) : ApiTestBase(fixture)
{
    private async Task<HttpResponseMessage> PostRawAsync(string? body, string? contentType = "application/json") =>
        await Client.SendAsync(Raw(HttpMethod.Post, "/api/suspenses", body, contentType));

    private async Task AssertNothingCreatedAsync()
    {
        await AssertLedgerUnchangedAsync();
        (await ListAsync()).Should().NotContain(t => t.Reference.StartsWith(Prefix));
    }

    public static TheoryData<string> BadReferences() => new()
    {
        "\"\"", "\"   \"", "\"\\t\\n\"", "null",
    };

    [Theory]
    [MemberData(nameof(BadReferences))]
    public async Task Blank_whitespace_or_null_reference_is_400_with_reference_error(string referenceJson)
    {
        var r = await PostRawAsync($"{{\"reference\":{referenceJson},\"amountMinor\":100}}");
        await InvalidAsync(r, "reference");
        await AssertLedgerUnchangedAsync();
    }

    [Fact]
    public async Task Missing_reference_is_400_with_reference_error()
    {
        await InvalidAsync(await PostRawAsync("""{"amountMinor":100}"""), "reference");
        await AssertLedgerUnchangedAsync();
    }

    [Fact]
    public async Task Reference_of_200_characters_is_accepted()
    {
        var reference = Prefix + new string('x', 200 - Prefix.Length);
        reference.Length.Should().Be(200);
        (await PostSuspenseAsync(reference, 1)).StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Reference_of_201_characters_is_400()
    {
        var reference = Prefix + new string('x', 201 - Prefix.Length);
        reference.Length.Should().Be(201);
        await InvalidAsync(await PostSuspenseAsync(reference, 1), "reference");
        await AssertNothingCreatedAsync();
    }

    [Fact]
    public async Task Very_long_reference_is_400()
    {
        await InvalidAsync(await PostSuspenseAsync(new string('y', 3000), 1), "reference");
        await AssertLedgerUnchangedAsync();
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("-20000")]
    [InlineData("1000000000001")]
    [InlineData("9223372036854775807")]
    public async Task Out_of_range_amount_is_400_with_amount_error(string amountJson)
    {
        var r = await PostRawAsync($"{{\"reference\":\"{Ref()}\",\"amountMinor\":{amountJson}}}");
        await InvalidAsync(r, "amountMinor");
        await AssertNothingCreatedAsync();
    }

    [Fact]
    public async Task Missing_amount_is_400_with_amount_error()
    {
        await InvalidAsync(await PostRawAsync($"{{\"reference\":\"{Ref()}\"}}"), "amountMinor");
        await AssertNothingCreatedAsync();
    }

    [Fact]
    public async Task Null_amount_is_400()
    {
        var r = await PostRawAsync($"{{\"reference\":\"{Ref()}\",\"amountMinor\":null}}");
        await InvalidAsync(r, "amountMinor");
        await AssertNothingCreatedAsync();
    }

    [Theory]
    [InlineData("\"20000\"")]
    [InlineData("200.5")]
    [InlineData("2e4")]
    [InlineData("true")]
    [InlineData("false")]
    [InlineData("{}")]
    [InlineData("{\"a\":1}")]
    [InlineData("[]")]
    [InlineData("[20000]")]
    [InlineData("9223372036854775808")]
    [InlineData("99999999999999999999999999")]
    public async Task Unparsable_amount_is_400_without_field_errors(string amountJson)
    {
        var r = await PostRawAsync($"{{\"reference\":\"{Ref()}\",\"amountMinor\":{amountJson}}}");
        await InvalidAsync(r, null);
        await AssertNothingCreatedAsync();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{")]
    [InlineData("{\"reference\":")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("\"text\"")]
    [InlineData("null")]
    public async Task Empty_or_malformed_body_is_400(string body)
    {
        var r = await PostRawAsync(body);
        await ProblemAsync(r, HttpStatusCode.BadRequest, "invalid_request");
        await AssertLedgerUnchangedAsync();
    }

    [Fact]
    public async Task Malformed_json_has_no_field_errors_and_no_parser_details()
    {
        var r = await PostRawAsync("{\"reference\": ");
        var root = await InvalidAsync(r, null);
        root.ToString().Should().NotContainAny("JsonException", "Path:", "LineNumber", "BytePositionInLine");
    }

    [Fact]
    public async Task No_body_is_400()
    {
        var r = await Client.SendAsync(Raw(HttpMethod.Post, "/api/suspenses", null));
        await ProblemAsync(r, HttpStatusCode.BadRequest, "invalid_request");
        await AssertLedgerUnchangedAsync();
    }

    [Theory]
    [InlineData("text/plain")]
    [InlineData("application/xml")]
    [InlineData("application/x-www-form-urlencoded")]
    public async Task Wrong_content_type_is_400(string contentType)
    {
        var r = await PostRawAsync(Create(Ref(), 100), contentType);
        await ProblemAsync(r, HttpStatusCode.BadRequest, "invalid_request");
        await AssertNothingCreatedAsync();
    }

    [Fact]
    public async Task Missing_content_type_is_400()
    {
        var r = await PostRawAsync(Create(Ref(), 100), null);
        await ProblemAsync(r, HttpStatusCode.BadRequest, "invalid_request");
        await AssertNothingCreatedAsync();
    }

    [Fact]
    public async Task Unknown_fields_are_ignored()
    {
        var r = await PostRawAsync($"{{\"reference\":\"{Ref()}\",\"amountMinor\":100,\"extra\":\"x\",\"status\":\"Committed\"}}");
        r.StatusCode.Should().Be(HttpStatusCode.Created);
        (await ReadTxAsync(r)).Should().Be(new TxDto(Ref(), 100, "Suspense"));
    }

    [Theory]
    [InlineData("commit")]
    [InlineData("unwind")]
    public async Task Whitespace_reference_in_path_is_400(string action)
    {
        var r = await Client.PostAsync($"/api/suspenses/%20/{action}", null);
        await ProblemAsync(r, HttpStatusCode.BadRequest, "invalid_request");
        await AssertLedgerUnchangedAsync();
    }

    [Theory]
    [InlineData("commit")]
    [InlineData("unwind")]
    public async Task Too_long_reference_in_path_is_400(string action)
    {
        var r = await Client.PostAsync($"/api/suspenses/{new string('z', 201)}/{action}", null);
        await ProblemAsync(r, HttpStatusCode.BadRequest, "invalid_request");
        await AssertLedgerUnchangedAsync();
    }

    [Theory]
    [InlineData("commit")]
    [InlineData("unwind")]
    public async Task Reference_of_200_characters_in_path_is_not_a_validation_error(string action)
    {
        var r = await Client.PostAsync($"/api/suspenses/{new string('z', 200)}/{action}", null);
        await ProblemAsync(r, HttpStatusCode.NotFound, "not_found");
    }

    [Theory]
    [InlineData("commit")]
    [InlineData("unwind")]
    public async Task Empty_path_segment_is_400_with_reference_error(string action)
    {
        var r = await Client.PostAsync($"/api/suspenses//{action}", null);
        await InvalidAsync(r, "reference");
        await AssertLedgerUnchangedAsync();
    }

    [Fact]
    public async Task Body_above_limit_is_400_never_500()
    {
        var body = $"{{\"reference\":\"{Ref()}\",\"amountMinor\":100,\"pad\":\"{new string('p', 5000)}\"}}";
        Encoding.UTF8.GetByteCount(body).Should().BeGreaterThan(4096);
        var r = await PostRawAsync(body);
        await ProblemAsync(r, HttpStatusCode.BadRequest, "invalid_request");
        await AssertNothingCreatedAsync();
    }

    [Fact]
    public async Task Huge_body_is_400_never_500()
    {
        var r = await PostRawAsync(new string(' ', 1_000_000) + Create(Ref(), 100));
        await ProblemAsync(r, HttpStatusCode.BadRequest, "invalid_request");
        await AssertNothingCreatedAsync();
    }

    [Fact]
    public async Task Aborted_body_is_400_never_500()
    {
        string status, text;
        if (External)
        {
            var uri = new Uri(ApiFixture.ExternalUrl!);
            using var tcp = new System.Net.Sockets.TcpClient();
            await tcp.ConnectAsync(uri.Host, uri.Port);
            var stream = tcp.GetStream();
            var head = $"POST /api/suspenses HTTP/1.1\r\nHost: {uri.Authority}\r\nContent-Type: application/json\r\nContent-Length: 500\r\nConnection: close\r\n\r\n{{\"reference\":\"{Ref()}\"";
            await stream.WriteAsync(Encoding.UTF8.GetBytes(head));
            tcp.Client.Shutdown(System.Net.Sockets.SocketShutdown.Send);
            using var reader = new StreamReader(stream);
            var all = await reader.ReadToEndAsync();
            status = all.Split("\r\n")[0];
            text = all;
            status.Should().Contain(" 400 ");
        }
        else
        {
            var ctx = await Fixture.Factory.Server.SendAsync(c =>
            {
                c.Request.Method = "POST";
                c.Request.Path = "/api/suspenses";
                c.Request.ContentType = "application/json";
                c.Request.ContentLength = 100;
                c.Request.Body = new AbortingStream("{\"reference\":\"" + Ref() + "\"");
            });
            ctx.Response.StatusCode.Should().Be(400);
            ctx.Response.ContentType.Should().StartWith("application/problem+json");
            using var reader = new StreamReader(ctx.Response.Body);
            text = await reader.ReadToEndAsync();
        }
        text.Should().Contain("\"code\":\"invalid_request\"");
        await AssertNothingCreatedAsync();
    }

    [Fact]
    public async Task Invalid_requests_leave_ledger_and_list_unchanged()
    {
        await PostSuspenseAsync(Ref("ok"), 1000);
        var ledger = await GetLedgerAsync();
        var list = await ListAsync();

        await PostRawAsync("{");
        await PostRawAsync($"{{\"reference\":\"{Ref("x")}\",\"amountMinor\":-5}}");
        await PostRawAsync($"{{\"reference\":\"{Ref("y")}\",\"amountMinor\":\"7\"}}");
        await PostRawAsync("""{"reference":" ","amountMinor":5}""");
        await Client.PostAsync("/api/suspenses/%20/commit", null);
        await Client.PostAsync("/api/suspenses//unwind", null);

        (await GetLedgerAsync()).Should().Be(ledger);
        (await ListAsync()).Should().BeEquivalentTo(list, o => o.WithStrictOrdering());
    }

    private sealed class AbortingStream(string firstChunk) : Stream
    {
        private bool _sent;
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new IOException("connection aborted");
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
        {
            if (_sent) throw new IOException("connection aborted");
            _sent = true;
            var bytes = Encoding.UTF8.GetBytes(firstChunk);
            bytes.CopyTo(buffer);
            return ValueTask.FromResult(bytes.Length);
        }
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct) =>
            ReadAsync(buffer.AsMemory(offset, count), ct).AsTask();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
