using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using CozyNest.Api.Tests.Infrastructure;
using CozyNest.Application.RealEstate;
using CozyNest.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CozyNest.Api.Tests.RealEstate;

public sealed class RealEstateEndpointsTests : IClassFixture<ApiTestFactory>
{
    private readonly ApiTestFactory _factory;
    private readonly HttpClient _client;

    public RealEstateEndpointsTests(ApiTestFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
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
    public async Task GetPropertiesBathroomWindowLimitAndCitySearchWorkAccuratelyOnRealDataset()
    {
        List<PropertyResponseDto>? withWindow = await _client.GetFromJsonAsync<List<PropertyResponseDto>>(
            "/api/properties?mode=rent&bathroomWindowOnly=true&limit=3");

        Assert.NotNull(withWindow);
        Assert.Equal(3, withWindow.Count);
        Assert.All(withWindow, p =>
        {
            Assert.Equal("rent", p.Mode);
            Assert.DoesNotContain("fără geam", p.Description, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("fara geam", p.Description, StringComparison.OrdinalIgnoreCase);
        });

        List<PropertyResponseDto>? bucuresti = await _client.GetFromJsonAsync<List<PropertyResponseDto>>(
            "/api/properties?mode=all&searchQuery=Bucuresti");

        Assert.NotNull(bucuresti);
        Assert.NotEmpty(bucuresti);
        Assert.DoesNotContain(bucuresti, p => p.Id == "prop-cj-15");
        Assert.All(bucuresti, p => Assert.Contains("București", p.Address, StringComparison.OrdinalIgnoreCase));

        List<PropertyResponseDto>? cluj = await _client.GetFromJsonAsync<List<PropertyResponseDto>>(
            "/api/properties?mode=all&searchQuery=Cluj");

        Assert.NotNull(cluj);
        Assert.NotEmpty(cluj);
        Assert.All(cluj, p => Assert.Contains("Cluj-Napoca", p.Address, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task GetPropertiesSortByPriceDescAndAscReturnStrictlyOrderedListings()
    {
        List<PropertyResponseDto>? desc = await _client.GetFromJsonAsync<List<PropertyResponseDto>>(
            "/api/properties?mode=rent&maxPrice=600&sortBy=price_desc");

        Assert.NotNull(desc);
        Assert.True(desc.Count >= 2);
        Assert.All(desc, p => Assert.True(p.Price <= 600m));

        for (int i = 1; i < desc.Count; i++)
        {
            Assert.True(desc[i - 1].Price >= desc[i].Price);
        }

        List<PropertyResponseDto>? asc = await _client.GetFromJsonAsync<List<PropertyResponseDto>>(
            "/api/properties?mode=rent&maxPrice=600&sortBy=price_asc");

        Assert.NotNull(asc);
        Assert.Equal(desc.Count, asc.Count);

        for (int i = 1; i < asc.Count; i++)
        {
            Assert.True(asc[i - 1].Price <= asc[i].Price);
        }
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
    public async Task SeedingIsIdempotentAndMatchesSharedDatasetsWithZeroDuplicates()
    {
        await CozyNestDbSeeder.InitializeAsync(_factory.Services);
        await CozyNestDbSeeder.InitializeAsync(_factory.Services);

        string repoRoot = ApiTestHost.FindRepositoryRoot();
        using JsonDocument neighborhoodsJson = JsonDocument.Parse(
            await File.ReadAllTextAsync(Path.Combine(repoRoot, "shared", "datasets", "cluj-neighborhoods.json")));
        using JsonDocument propertiesJson = JsonDocument.Parse(
            await File.ReadAllTextAsync(Path.Combine(repoRoot, "shared", "datasets", "cluj-properties.json")));

        int expectedNeighborhoods = neighborhoodsJson.RootElement.GetArrayLength();
        int expectedProperties = propertiesJson.RootElement.GetArrayLength();

        (int neighborhoodCount, int distinctNeighborhoods, int propertyCount, int distinctProperties) =
            await _factory.QueryDbAsync(async db =>
            {
                List<string> nIds = await db.Neighborhoods.Select(n => n.Id).ToListAsync();
                List<string> pIds = await db.Properties.Select(p => p.Id).ToListAsync();

                return (
                    nIds.Count,
                    nIds.Distinct(StringComparer.OrdinalIgnoreCase).Count(),
                    pIds.Count,
                    pIds.Distinct(StringComparer.OrdinalIgnoreCase).Count());
            });

        Assert.Equal(expectedNeighborhoods, neighborhoodCount);
        Assert.Equal(expectedNeighborhoods, distinctNeighborhoods);
        Assert.Equal(expectedProperties, propertyCount);
        Assert.Equal(expectedProperties, distinctProperties);
    }

    [Fact]
    public async Task GetPropertiesCombinedRentBudgetHeatingVibesAndTrapExclusion()
    {
        List<PropertyResponseDto>? filtered = await _client.GetFromJsonAsync<List<PropertyResponseDto>>(
            "/api/properties?mode=rent&maxPrice=750&centralHeatingOnly=true&vibeTags=cozy,bright&excludeIds=prop-cj-09");

        Assert.NotNull(filtered);
        Assert.NotEmpty(filtered);
        Assert.DoesNotContain(filtered, p => p.Id == "prop-cj-09");
        Assert.All(filtered, p =>
        {
            Assert.Equal("rent", p.Mode);
            Assert.True(p.Price <= 750m);
            Assert.Equal("central_own", p.HeatingType);
            Assert.True(p.VibeTags.Contains("cozy") || p.VibeTags.Contains("bright"));
            Assert.DoesNotContain("outdated-furniture", p.VibeTags);
        });
    }

    [Fact]
    public async Task ComparePropertiesWithUnknownIdReturnsPropertyNotFoundProblemJson()
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync(
            "/api/properties/compare",
            new PropertyCompareRequestDto { PropertyIds = ["prop-cj-01", "prop-unknown-999"] });

        await AssertProblemCodeAsync(response, HttpStatusCode.UnprocessableEntity, "property-not-found");
    }

    [Fact]
    public async Task ViewingsEndpointsAreRemovedAndReturnNotFound()
    {
        HttpResponseMessage getResponse = await _client.GetAsync("/api/viewings");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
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
