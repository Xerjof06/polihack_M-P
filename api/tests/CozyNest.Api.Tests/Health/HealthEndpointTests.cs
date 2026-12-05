using System.Net;
using System.Net.Http.Json;

using CozyNest.Api.Tests.Infrastructure;
using CozyNest.Application.Health;

namespace CozyNest.Api.Tests.Health;

public sealed class HealthEndpointTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;

    public HealthEndpointTests(ApiTestFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task HealthReturnsHealthyAndNoStore()
    {
        HttpResponseMessage response = await _client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());

        HealthResponseDto? body = await response.Content.ReadFromJsonAsync<HealthResponseDto>();
        Assert.NotNull(body);
        Assert.Equal(HealthStatuses.Healthy, body.Status);
        Assert.Equal(HealthStatuses.Healthy, body.Checks.Database);
    }
}
