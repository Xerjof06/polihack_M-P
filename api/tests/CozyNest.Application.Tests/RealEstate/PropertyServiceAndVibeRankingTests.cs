using CozyNest.Application.Errors;
using CozyNest.Application.RealEstate;
using CozyNest.Domain.RealEstate;

namespace CozyNest.Application.Tests.RealEstate;

public sealed class PropertyServiceAndVibeRankingTests
{
    private static Neighborhood CreateNeighborhood() =>
        new(
            "gheorgheni",
            "Gheorgheni",
            "Cluj-Napoca",
            11.5m,
            2750m,
            8,
            8,
            9,
            ["Parcul Est"]);

    private static PropertyListing CreateProperty(
        string id,
        IReadOnlyList<string> vibeTags,
        int cozyScore,
        int lightScore,
        decimal price = 620m,
        string neighborhoodId = "gheorgheni") =>
        new(
            id,
            $"Listing {id}",
            ListingModes.Rent,
            price,
            52,
            2,
            2,
            5,
            true,
            2020,
            neighborhoodId,
            "Str. Test 1",
            46.77,
            23.62,
            HeatingTypes.CentralOwn,
            true,
            true,
            true,
            lightScore,
            cozyScore,
            vibeTags,
            ["/images/properties/prop-cj-01.jpg"],
            "Descriere apartament",
            [],
            "Owner");

    [Theory]
    [InlineData("cozy")]
    [InlineData("bright")]
    [InlineData("scandinavian")]
    [InlineData("modern")]
    public async Task PositiveVibeFilterExcludesOutdatedFurnitureAndRanksMatchingListingsFirst(string positiveVibe)
    {
        PropertyListing strongMatch = CreateProperty("prop-strong", [positiveVibe, "cozy", "bright", "modern"], cozyScore: 9, lightScore: 9);
        PropertyListing partialMatch = CreateProperty("prop-partial", [positiveVibe], cozyScore: 6, lightScore: 6);
        PropertyListing outdated = CreateProperty("prop-outdated", [positiveVibe, "outdated-furniture"], cozyScore: 3, lightScore: 5);

        var service = new PropertyService(
            new InMemoryPropertyRepo([outdated, partialMatch, strongMatch]),
            new InMemoryNeighborhoodRepo([CreateNeighborhood()]),
            new FairPriceService(),
            new TrueCostService());

        IReadOnlyList<PropertyResponseDto> results = await service.Search(
            new PropertyFilterQuery(Mode: ListingModes.Rent, VibeTags: [positiveVibe]));

        Assert.Equal(2, results.Count);
        Assert.DoesNotContain(results, r => r.Id == "prop-outdated");
        Assert.Equal("prop-strong", results[0].Id);
        Assert.True(results[0].VibeMatchPercent > results[1].VibeMatchPercent);
    }

    [Fact]
    public async Task UnfilteredSearchPenalizesOutdatedFurnitureBelowPositiveVibeListings()
    {
        PropertyListing modern = CreateProperty("prop-modern", ["cozy", "bright", "scandinavian"], cozyScore: 8, lightScore: 8);
        PropertyListing outdated = CreateProperty("prop-outdated", ["outdated-furniture"], cozyScore: 8, lightScore: 8);

        var service = new PropertyService(
            new InMemoryPropertyRepo([outdated, modern]),
            new InMemoryNeighborhoodRepo([CreateNeighborhood()]),
            new FairPriceService(),
            new TrueCostService());

        IReadOnlyList<PropertyResponseDto> results = await service.Search(new PropertyFilterQuery(Mode: ListingModes.Rent));

        Assert.Equal(2, results.Count);
        Assert.Equal("prop-modern", results[0].Id);
        Assert.True(results[0].VibeMatchPercent > results[1].VibeMatchPercent);
    }

    [Fact]
    public async Task MissingNeighborhoodOrZeroComparablesHandledCleanlyWithoutCrashing()
    {
        PropertyListing orphanProperty = CreateProperty("prop-orphan", ["cozy"], cozyScore: 8, lightScore: 8, neighborhoodId: "unknown-zone");

        var service = new PropertyService(
            new InMemoryPropertyRepo([orphanProperty]),
            new InMemoryNeighborhoodRepo([]),
            new FairPriceService(),
            new TrueCostService());

        IReadOnlyList<PropertyResponseDto> searchResults = await service.Search(new PropertyFilterQuery(Mode: ListingModes.Rent));
        Assert.Empty(searchResults);

        Outcome<PropertyAnalysisResponseDto> analysisOutcome = await service.GetAnalysis("prop-orphan");
        Assert.NotNull(analysisOutcome.Refusal);
        Assert.Equal(ErrorCode.NeighborhoodNotFound, analysisOutcome.Refusal.Code);
    }

    [Fact]
    public async Task BathroomWindowOnlyAndSearchQueryExcludeNegativeBathroomWindowDescriptions()
    {
        PropertyListing withWindow1 = new(
            "prop-win-1", "Apt 1", ListingModes.Rent, 650m, 50, 2, 2, 5, true, 2020,
            "gheorgheni", "Str. A 1, Gheorgheni, Cluj-Napoca", 46.77, 23.62, HeatingTypes.CentralOwn,
            true, true, true, 8, 8, ["cozy"], ["/img.jpg"], "Apartament luminos. Dispune de geam la baie.", [], "Owner");
        PropertyListing withWindow2 = new(
            "prop-win-2", "Apt 2", ListingModes.Rent, 680m, 54, 2, 3, 5, true, 2021,
            "gheorgheni", "Str. B 2, Gheorgheni, Cluj-Napoca", 46.77, 23.62, HeatingTypes.CentralOwn,
            true, true, true, 8, 8, ["cozy"], ["/img.jpg"], "Baie cu geam pentru aerisire naturală.", [], "Owner");
        PropertyListing withoutWindow = new(
            "prop-no-win", "Apt 3", ListingModes.Rent, 600m, 48, 2, 1, 5, true, 2019,
            "gheorgheni", "Str. C 3, Gheorgheni, Cluj-Napoca", 46.77, 23.62, HeatingTypes.CentralOwn,
            true, true, true, 7, 7, ["cozy"], ["/img.jpg"], "Bloc nou. Baie fără geam, cu ventilație mecanică.", [], "Owner");

        var service = new PropertyService(
            new InMemoryPropertyRepo([withWindow1, withWindow2, withoutWindow]),
            new InMemoryNeighborhoodRepo([CreateNeighborhood()]),
            new FairPriceService(),
            new TrueCostService());

        IReadOnlyList<PropertyResponseDto> structuredResults = await service.Search(
            new PropertyFilterQuery(Mode: ListingModes.Rent, BathroomWindowOnly: true));

        Assert.Equal(2, structuredResults.Count);
        Assert.DoesNotContain(structuredResults, r => r.Id == "prop-no-win");

        IReadOnlyList<PropertyResponseDto> textResults = await service.Search(
            new PropertyFilterQuery(Mode: ListingModes.Rent, SearchQuery: "geam la baie"));

        Assert.Equal(2, textResults.Count);
        Assert.DoesNotContain(textResults, r => r.Id == "prop-no-win");
    }

    [Fact]
    public async Task LimitCapsResultCountWithoutRestrictingRooms()
    {
        List<PropertyListing> listings =
        [
            CreateProperty("prop-1", ["cozy"], 9, 9, price: 500m),
            CreateProperty("prop-2", ["cozy"], 8, 8, price: 550m),
            CreateProperty("prop-3", ["cozy"], 7, 7, price: 600m),
            CreateProperty("prop-4", ["cozy"], 6, 6, price: 650m),
        ];

        var service = new PropertyService(
            new InMemoryPropertyRepo(listings),
            new InMemoryNeighborhoodRepo([CreateNeighborhood()]),
            new FairPriceService(),
            new TrueCostService());

        IReadOnlyList<PropertyResponseDto> results = await service.Search(
            new PropertyFilterQuery(Mode: ListingModes.Rent, Limit: 3));

        Assert.Equal(3, results.Count);
        Assert.All(results, r => Assert.Equal(2, r.Rooms));
    }

    [Fact]
    public async Task CitySearchMatchesOnlyTargetCityAndExcludesSameNameStreetInOtherCity()
    {
        Neighborhood clujMarasti = new("marasti", "Mărăști", "Cluj-Napoca", 11m, 2500m, 8, 7, 9, []);
        Neighborhood bucurestiTineretului = new("buc-tineretului", "Tineretului", "București", 12m, 2400m, 8, 8, 9, []);

        PropertyListing clujOnBucurestiStreet = new(
            "prop-cj-15", "Apt Cluj", ListingModes.Rent, 620m, 55, 2, 3, 8, true, 2018,
            "marasti", "Str. București nr. 78, Mărăști, Cluj-Napoca", 46.77, 23.61, HeatingTypes.CentralOwn,
            true, false, true, 7, 7, ["modern"], ["/img.jpg"], "Apartament Cluj", [], "Owner");
        PropertyListing bucurestiApt = new(
            "prop-ro-01", "Apt București", ListingModes.Rent, 650m, 58, 2, 4, 8, true, 2020,
            "buc-tineretului", "B-dul Tineretului nr. 14, București", 44.41, 26.10, HeatingTypes.CentralOwn,
            true, true, true, 8, 8, ["cozy"], ["/img.jpg"], "Apartament București", [], "Owner");

        var service = new PropertyService(
            new InMemoryPropertyRepo([clujOnBucurestiStreet, bucurestiApt]),
            new InMemoryNeighborhoodRepo([clujMarasti, bucurestiTineretului]),
            new FairPriceService(),
            new TrueCostService());

        IReadOnlyList<PropertyResponseDto> bucurestiResults = await service.Search(
            new PropertyFilterQuery(Mode: ListingModes.Rent, SearchQuery: "București"));

        Assert.Single(bucurestiResults);
        Assert.Equal("prop-ro-01", bucurestiResults[0].Id);

        IReadOnlyList<PropertyResponseDto> clujResults = await service.Search(
            new PropertyFilterQuery(Mode: ListingModes.Rent, SearchQuery: "Cluj"));

        Assert.Single(clujResults);
        Assert.Equal("prop-cj-15", clujResults[0].Id);
    }

    [Fact]
    public async Task SortByPriceDescendingAndAscendingOrderListingsDeterministically()
    {
        List<PropertyListing> listings =
        [
            CreateProperty("prop-500", ["cozy"], 9, 9, price: 500m),
            CreateProperty("prop-590", ["cozy"], 5, 5, price: 590m),
            CreateProperty("prop-420", ["cozy"], 7, 7, price: 420m),
        ];

        var service = new PropertyService(
            new InMemoryPropertyRepo(listings),
            new InMemoryNeighborhoodRepo([CreateNeighborhood()]),
            new FairPriceService(),
            new TrueCostService());

        IReadOnlyList<PropertyResponseDto> desc = await service.Search(
            new PropertyFilterQuery(Mode: ListingModes.Rent, MaxPrice: 600m, SortBy: "price_desc"));

        Assert.Equal(["prop-590", "prop-500", "prop-420"], desc.Select(p => p.Id));

        IReadOnlyList<PropertyResponseDto> asc = await service.Search(
            new PropertyFilterQuery(Mode: ListingModes.Rent, MaxPrice: 600m, SortBy: "price_asc"));

        Assert.Equal(["prop-420", "prop-500", "prop-590"], asc.Select(p => p.Id));
    }

    [Fact]
    public async Task MinPriceAndMaxPriceFilterStrictlyWithinRange()
    {
        List<PropertyListing> listings =
        [
            CreateProperty("prop-385", ["cozy"], 9, 9, price: 385m),
            CreateProperty("prop-420", ["cozy"], 8, 8, price: 420m),
            CreateProperty("prop-480", ["cozy"], 7, 7, price: 480m),
            CreateProperty("prop-520", ["cozy"], 6, 6, price: 520m),
        ];

        var service = new PropertyService(
            new InMemoryPropertyRepo(listings),
            new InMemoryNeighborhoodRepo([CreateNeighborhood()]),
            new FairPriceService(),
            new TrueCostService());

        IReadOnlyList<PropertyResponseDto> results = await service.Search(
            new PropertyFilterQuery(Mode: ListingModes.Rent, MinPrice: 400m, MaxPrice: 500m, Limit: 2));

        Assert.Equal(2, results.Count);
        Assert.All(results, r => Assert.InRange(r.Price, 400m, 500m));
    }

    [Fact]
    public async Task ElevatorGroundFloorAndRedFlagFiltersExcludeUnwantedListings()
    {
        PropertyListing cleanWithElevator = new(
            "prop-clean", "Clean", ListingModes.Rent, 600m, 55, 2, 3, 6, true, 2020,
            "gheorgheni", "Str. A, Gheorgheni, Cluj-Napoca", 46.77, 23.62, HeatingTypes.CentralOwn,
            true, true, true, 8, 8, ["modern"], ["/img.jpg"], "Curat", [], "Owner");
        PropertyListing groundFloor = new(
            "prop-ground", "Ground", ListingModes.Rent, 550m, 50, 2, 0, 4, true, 2018,
            "gheorgheni", "Str. B, Gheorgheni, Cluj-Napoca", 46.77, 23.62, HeatingTypes.CentralOwn,
            true, true, true, 7, 7, ["modern"], ["/img.jpg"], "Parter", [], "Owner");
        PropertyListing noElevatorWithFlags = new(
            "prop-trap", "Trap", ListingModes.Rent, 400m, 45, 2, 4, 4, false, 1978,
            "gheorgheni", "Str. C, Gheorgheni, Cluj-Napoca", 46.77, 23.62, HeatingTypes.District,
            false, false, false, 5, 5, ["outdated-furniture"], ["/img.jpg"], "Fără lift", ["Etaj 4 fără lift"], "Owner");

        var service = new PropertyService(
            new InMemoryPropertyRepo([cleanWithElevator, groundFloor, noElevatorWithFlags]),
            new InMemoryNeighborhoodRepo([CreateNeighborhood()]),
            new FairPriceService(),
            new TrueCostService());

        IReadOnlyList<PropertyResponseDto> results = await service.Search(
            new PropertyFilterQuery(
                Mode: ListingModes.Rent,
                HasElevatorOnly: true,
                ExcludeGroundFloor: true,
                ExcludeRedFlags: true));

        Assert.Single(results);
        Assert.Equal("prop-clean", results[0].Id);
    }

    private sealed class InMemoryPropertyRepo(IReadOnlyList<PropertyListing> items) : IPropertyRepository
    {
        public Task<IReadOnlyList<PropertyListing>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(items);

        public Task<PropertyListing?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
            Task.FromResult(items.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase)));
    }

    private sealed class InMemoryNeighborhoodRepo(IReadOnlyList<Neighborhood> items) : INeighborhoodRepository
    {
        public Task<IReadOnlyList<Neighborhood>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(items);

        public Task<Neighborhood?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
            Task.FromResult(items.FirstOrDefault(n => string.Equals(n.Id, id, StringComparison.OrdinalIgnoreCase)));
    }
}

