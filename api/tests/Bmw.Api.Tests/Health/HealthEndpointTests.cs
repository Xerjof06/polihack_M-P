using System.Net;
using System.Text.Json;

using Bmw.Api.Observability;
using Bmw.Api.Tests.Infrastructure;

namespace Bmw.Api.Tests.Health;

public sealed class HealthEndpointTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;

    public HealthEndpointTests(ApiTestFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetHealthReturnsOkHealthyWithNoStoreAndCorrelationId()
    {
        using HttpResponseMessage response = await _client.GetAsync("/api/health");
        string content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        Assert.True(response.Headers.TryGetValues(ObservabilityFields.CorrelationIdHeader, out IEnumerable<string>? ids));
        Assert.False(string.IsNullOrWhiteSpace(Assert.Single(ids)));

        using var jsonDoc = JsonDocument.Parse(content);
        JsonElement root = jsonDoc.RootElement;

        Assert.Equal("Healthy", root.GetProperty("status").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("service").GetString()));
        Assert.Equal("Healthy", root.GetProperty("checks").GetProperty("datasets").GetString());
    }
}
