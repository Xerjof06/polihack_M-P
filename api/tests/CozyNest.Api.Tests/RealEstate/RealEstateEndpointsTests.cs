using System.Net;
using System.Net.Http.Json;

using CozyNest.Api.Tests.Infrastructure;
using CozyNest.Application.RealEstate;

namespace CozyNest.Api.Tests.RealEstate;

public sealed class RealEstateEndpointsTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;

    public RealEstateEndpointsTests(ApiTestFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetPropertiesSupportsModeAndVibeFiltering()
    {
        List<PropertyResponseDto>? cozyRentals = await _client.GetFromJsonAsync<List<PropertyResponseDto>>(
            "/api/properties?mode=rent&vibeTags=cozy");

        Assert.NotNull(cozyRentals);
        Assert.NotEmpty(cozyRentals);
        Assert.All(cozyRentals, p => Assert.Equal("rent", p.Mode));
        Assert.DoesNotContain(cozyRentals, p => p.VibeTags.Contains("outdated-furniture"));
    }

    [Fact]
    public async Task GetPropertyAnalysisReturnsDeterministicFairPriceAndTrueCost()
    {
        PropertyAnalysisResponseDto? analysis = await _client.GetFromJsonAsync<PropertyAnalysisResponseDto>(
            "/api/properties/prop-cj-03/analysis");

        Assert.NotNull(analysis);
        Assert.Equal("prop-cj-03", analysis.Property.Id);
        Assert.True(analysis.TrueCost.TotalMonthlyRentCost > analysis.Property.Price);
        Assert.True(analysis.FairPrice.SuggestedNegotiationTarget < analysis.Property.Price);
    }

    [Fact]
    public async Task ComparePropertiesReturnsNormalizedMatrix()
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync(
            "/api/properties/compare",
            new PropertyCompareRequestDto { PropertyIds = ["prop-cj-01", "prop-cj-02"] });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        PropertyComparisonResponseDto? comparison = await response.Content.ReadFromJsonAsync<PropertyComparisonResponseDto>();

        Assert.NotNull(comparison);
        Assert.Equal(2, comparison.Items.Count);
        Assert.False(string.IsNullOrWhiteSpace(comparison.BestValuePropertyId));
    }

    [Fact]
    public async Task CreateViewingPersistsAndReturnsConfirmedRequest()
    {
        var payload = new CreateViewingRequestDto
        {
            PropertyId = "prop-cj-01",
            UserId = "home-seeker-demo",
            ProposedDateTime = DateTimeOffset.UtcNow.AddDays(2),
            ProposedPrice = 600m,
            MessageToOwner = "Bună ziua, aș dori să vizitez apartamentul săptămâna aceasta.",
        };

        HttpResponseMessage createResponse = await _client.PostAsJsonAsync("/api/viewings", payload);
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);

        ViewingRequestResponseDto? created = await createResponse.Content.ReadFromJsonAsync<ViewingRequestResponseDto>();
        Assert.NotNull(created);
        Assert.Equal("confirmed", created.Status);

        List<ViewingRequestResponseDto>? all = await _client.GetFromJsonAsync<List<ViewingRequestResponseDto>>("/api/viewings");
        Assert.NotNull(all);
        Assert.Contains(all, item => item.Id == created.Id);
    }

    [Fact]
    public async Task GetNeighborhoodsSupportsETagCaching()
    {
        HttpResponseMessage first = await _client.GetAsync("/api/neighborhoods");
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.NotNull(first.Headers.ETag);

        using var secondRequest = new HttpRequestMessage(HttpMethod.Get, "/api/neighborhoods");
        secondRequest.Headers.IfNoneMatch.Add(first.Headers.ETag);
        HttpResponseMessage second = await _client.SendAsync(secondRequest);

        Assert.Equal(HttpStatusCode.NotModified, second.StatusCode);
    }

    [Fact]
    public async Task DeleteViewingsClearsSavedRequestsInDevelopment()
    {
        var payload = new CreateViewingRequestDto
        {
            PropertyId = "prop-cj-01",
            UserId = "home-seeker-reset-test",
            ProposedDateTime = DateTimeOffset.UtcNow.AddDays(3),
            ProposedPrice = 590m,
            MessageToOwner = "Test reset demo.",
        };

        HttpResponseMessage createResponse = await _client.PostAsJsonAsync("/api/viewings", payload);
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);

        HttpResponseMessage deleteResponse = await _client.DeleteAsync("/api/viewings");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        List<ViewingRequestResponseDto>? all = await _client.GetFromJsonAsync<List<ViewingRequestResponseDto>>("/api/viewings");
        Assert.NotNull(all);
        Assert.Empty(all);
    }
}
