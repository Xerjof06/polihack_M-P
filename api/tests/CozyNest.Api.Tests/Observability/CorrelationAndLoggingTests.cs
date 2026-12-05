using System.Text.Json;

using CozyNest.Api.Observability;
using CozyNest.Api.Tests.Infrastructure;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace CozyNest.Api.Tests.Observability;

public sealed class CorrelationAndLoggingTests : IClassFixture<ApiTestFactory>
{
    private const string SensitiveValue = "sk-secret-value-never-log";

    private static readonly string[] _allowedFields =
    [
        "timestamp",
        "level",
        "category",
        "message",
        "correlationId",
        "exception",
        "method",
        "route",
        "statusCode",
        "durationMs",
    ];

    private readonly HttpClient _client;

    public CorrelationAndLoggingTests(ApiTestFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task InboundCorrelationIdIsIgnoredAndApiGeneratesOwnId()
    {
        const string inbound = "0123456789abcdef0123456789abcdef";
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/health");
        request.Headers.TryAddWithoutValidation(ObservabilityFields.CorrelationIdHeader, inbound);

        using HttpResponseMessage response = await _client.SendAsync(request);

        Assert.True(response.Headers.TryGetValues(ObservabilityFields.CorrelationIdHeader, out IEnumerable<string>? values));
        string generated = Assert.Single(values);
        Assert.NotEqual(inbound, generated);
        Assert.Equal(32, generated.Length);
    }

    [Fact]
    public void JsonLogConsoleFormatterExcludesExceptionMessageAndNonContractFields()
    {
        var formatter = new JsonLogConsoleFormatter();
        var scopes = new LoggerExternalScopeProvider();
        using IDisposable scope = scopes.Push(new Dictionary<string, object?>
        {
            [ObservabilityFields.CorrelationIdScopeKey] = "abc123",
            ["ClientIp"] = SensitiveValue,
        });

        var state = new List<KeyValuePair<string, object?>>
        {
            new("{OriginalFormat}", "Processing {Item}"),
            new("Secret", SensitiveValue),
        };
        var exception = new InvalidOperationException("Boom " + SensitiveValue);
        var entry = new LogEntry<List<KeyValuePair<string, object?>>>(
            LogLevel.Error,
            "CozyNest.Application.RealEstate.Sample",
            new EventId(1, "Sample"),
            state,
            exception,
            (_, _) => "Processing item");

        using var writer = new StringWriter();
        formatter.Write(in entry, scopes, writer);

        string raw = writer.ToString();
        Assert.DoesNotContain(SensitiveValue, raw, StringComparison.Ordinal);

        using var doc = JsonDocument.Parse(raw);

        foreach (JsonProperty prop in doc.RootElement.EnumerateObject())
        {
            Assert.Contains(prop.Name, _allowedFields);
        }

        Assert.Equal("abc123", doc.RootElement.GetProperty("correlationId").GetString());
        Assert.Equal("System.InvalidOperationException", doc.RootElement.GetProperty("exception").GetProperty("type").GetString());
        Assert.False(doc.RootElement.GetProperty("exception").TryGetProperty("message", out _));
    }
}
