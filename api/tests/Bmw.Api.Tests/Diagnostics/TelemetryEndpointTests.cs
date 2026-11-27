using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Bmw.Api.Tests.Infrastructure;
using Bmw.Application.Diagnostics;

namespace Bmw.Api.Tests.Diagnostics;

public sealed class TelemetryEndpointTests : IClassFixture<ApiTestFactory>
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly HttpClient _client;

    public TelemetryEndpointTests(ApiTestFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetVehiclesReturnsThreeProfilesAndSupportsETag304()
    {
        using HttpResponseMessage initial = await _client.GetAsync("/api/telemetry/vehicles");

        Assert.Equal(HttpStatusCode.OK, initial.StatusCode);
        Assert.NotNull(initial.Headers.ETag);

        IReadOnlyList<VehicleProfileResponseDto>? vehicles =
            await initial.Content.ReadFromJsonAsync<IReadOnlyList<VehicleProfileResponseDto>>(_jsonOptions);
        Assert.NotNull(vehicles);
        Assert.Equal(3, vehicles.Count);

        using var conditional = new HttpRequestMessage(HttpMethod.Get, "/api/telemetry/vehicles");
        conditional.Headers.IfNoneMatch.Add(initial.Headers.ETag);

        using HttpResponseMessage cached = await _client.SendAsync(conditional);
        Assert.Equal(HttpStatusCode.NotModified, cached.StatusCode);
    }

    [Fact]
    public async Task GetKnowledgeReturnsArticlesWithETag()
    {
        using HttpResponseMessage response = await _client.GetAsync("/api/telemetry/knowledge");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(response.Headers.ETag);

        IReadOnlyList<KnowledgeArticleResponseDto>? articles =
            await response.Content.ReadFromJsonAsync<IReadOnlyList<KnowledgeArticleResponseDto>>(_jsonOptions);
        Assert.NotNull(articles);
        Assert.True(articles.Count >= 4);
    }
}
