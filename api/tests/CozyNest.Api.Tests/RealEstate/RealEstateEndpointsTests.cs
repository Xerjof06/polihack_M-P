using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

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
    public async Task GetPropertiesModeAllReturnsRentAndBuyAndIgnoresRentScaleMaxPrice()
    {
        List<PropertyResponseDto>? allMode = await _client.GetFromJsonAsync<List<PropertyResponseDto>>(
            "/api/properties?mode=all&maxPrice=900");

        Assert.NotNull(allMode);
        Assert.Contains(allMode, p => p.Mode == "rent");
        Assert.Contains(allMode, p => p.Mode == "buy");
        Assert.All(allMode, p => Assert.False(string.IsNullOrWhiteSpace(p.NeighborhoodName)));
    }

    [Fact]
    public async Task GetPropertiesSearchQueryIsDiacriticInsensitiveAndMatchesNeighborhood()
    {
        List<PropertyResponseDto>? manastur = await _client.GetFromJsonAsync<List<PropertyResponseDto>>(
            "/api/properties?mode=all&searchQuery=manastur");
        List<PropertyResponseDto>? floresti = await _client.GetFromJsonAsync<List<PropertyResponseDto>>(
            "/api/properties?mode=all&searchQuery=floresti");

        Assert.NotNull(manastur);
        Assert.NotEmpty(manastur);
        Assert.Contains(manastur, p => p.NeighborhoodId == "manastur");

        Assert.NotNull(floresti);
        Assert.NotEmpty(floresti);
        Assert.Contains(floresti, p => p.Address.Contains("Florești", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task GetPropertiesRoomsThreeReturnsThreeAndFourPlusRooms()
    {
        List<PropertyResponseDto>? threePlus = await _client.GetFromJsonAsync<List<PropertyResponseDto>>(
            "/api/properties?mode=all&rooms=3");

        Assert.NotNull(threePlus);
        Assert.NotEmpty(threePlus);
        Assert.All(threePlus, p => Assert.True(p.Rooms >= 3));
        Assert.Contains(threePlus, p => p.Rooms == 3);
        Assert.Contains(threePlus, p => p.Rooms >= 4);
    }

    [Fact]
    public async Task GetPropertiesCombinedFiltersWorkDeterministically()
    {
        List<PropertyResponseDto>? filtered = await _client.GetFromJsonAsync<List<PropertyResponseDto>>(
            "/api/properties?mode=rent&maxPrice=700&centralHeatingOnly=true&petFriendly=true&workFromHomeReady=true&vibeTags=cozy&excludeIds=prop-cj-01");

        Assert.NotNull(filtered);
        Assert.DoesNotContain(filtered, p => p.Id == "prop-cj-01");
        Assert.All(filtered, p =>
        {
            Assert.Equal("rent", p.Mode);
            Assert.True(p.Price <= 700m);
            Assert.Equal("central_own", p.HeatingType);
            Assert.True(p.PetFriendly);
            Assert.True(p.WorkFromHomeReady);
            Assert.Contains("cozy", p.VibeTags);
        });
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

    [Fact]
    public async Task GetAnalysisForTrapListingReturnsHighWinterCostAndRedFlags()
    {
        PropertyAnalysisResponseDto? analysis = await _client.GetFromJsonAsync<PropertyAnalysisResponseDto>(
            "/api/properties/prop-cj-09/analysis");

        Assert.NotNull(analysis);
        Assert.Equal("suspicious_red_flags", analysis.FairPrice.Verdict);
        Assert.True(analysis.Property.RedFlags.Count >= 2);
        Assert.True(analysis.TrueCost.EstimatedWinterUtilities > 200m);
        Assert.Equal(
            analysis.Property.Price + analysis.TrueCost.EstimatedWinterUtilities,
            analysis.TrueCost.TotalMonthlyRentCost);
    }

    [Fact]
    public async Task UnknownPropertyIdReturnsUnprocessableProblemJsonWithPropertyNotFoundCode()
    {
        HttpResponseMessage detailResponse = await _client.GetAsync("/api/properties/prop-missing");
        await AssertProblemCodeAsync(detailResponse, HttpStatusCode.UnprocessableEntity, "property-not-found");

        HttpResponseMessage analysisResponse = await _client.GetAsync("/api/properties/prop-missing/analysis");
        await AssertProblemCodeAsync(analysisResponse, HttpStatusCode.UnprocessableEntity, "property-not-found");
    }

    [Fact]
    public async Task ComparePropertiesSupportsThreeIdsAndRejectsInvalidCountsWithProblemJson()
    {
        HttpResponseMessage threeResponse = await _client.PostAsJsonAsync(
            "/api/properties/compare",
            new PropertyCompareRequestDto { PropertyIds = ["prop-cj-01", "prop-cj-02", "prop-cj-03"] });
        Assert.Equal(HttpStatusCode.OK, threeResponse.StatusCode);

        PropertyComparisonResponseDto? three = await threeResponse.Content.ReadFromJsonAsync<PropertyComparisonResponseDto>();
        Assert.NotNull(three);
        Assert.Equal(3, three.Items.Count);

        foreach (IReadOnlyList<string> invalidIds in new IReadOnlyList<string>[]
        {
            [],
            ["prop-cj-01"],
            ["prop-cj-01", "prop-cj-02", "prop-cj-03", "prop-cj-06"],
        })
        {
            HttpResponseMessage invalidResponse = await _client.PostAsJsonAsync(
                "/api/properties/compare",
                new PropertyCompareRequestDto { PropertyIds = invalidIds });

            await AssertProblemCodeAsync(invalidResponse, HttpStatusCode.UnprocessableEntity, "invalid-comparison-count");
        }
    }

    [Fact]
    public async Task CreateViewingRejectsUnknownPropertyAndNonPositivePriceWithProblemJson()
    {
        HttpResponseMessage missingPropertyResponse = await _client.PostAsJsonAsync(
            "/api/viewings",
            new CreateViewingRequestDto
            {
                PropertyId = "prop-missing",
                UserId = "home-seeker-demo",
                ProposedDateTime = DateTimeOffset.UtcNow.AddDays(2),
                ProposedPrice = 600m,
                MessageToOwner = "Bună ziua, aș dori să programez o vizionare.",
            });
        await AssertProblemCodeAsync(missingPropertyResponse, HttpStatusCode.UnprocessableEntity, "property-not-found");

        HttpResponseMessage invalidPriceResponse = await _client.PostAsJsonAsync(
            "/api/viewings",
            new CreateViewingRequestDto
            {
                PropertyId = "prop-cj-01",
                UserId = "home-seeker-demo",
                ProposedDateTime = DateTimeOffset.UtcNow.AddDays(2),
                ProposedPrice = 0m,
                MessageToOwner = "Bună ziua, aș dori să programez o vizionare.",
            });
        await AssertProblemCodeAsync(invalidPriceResponse, HttpStatusCode.UnprocessableEntity, "invalid-value");
    }

    private static async Task AssertProblemCodeAsync(
        HttpResponseMessage response,
        HttpStatusCode expectedStatus,
        string expectedCode)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using JsonDocument doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(expectedCode, doc.RootElement.GetProperty("code").GetString());
    }
}
