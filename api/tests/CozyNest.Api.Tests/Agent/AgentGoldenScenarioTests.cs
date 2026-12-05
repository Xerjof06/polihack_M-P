using System.Text.Json;

using CozyNest.Api.Tests.Infrastructure;
using CozyNest.Application.Agent;
using CozyNest.Application.RealEstate;
using CozyNest.Domain.RealEstate;

using Microsoft.Extensions.DependencyInjection;

namespace CozyNest.Api.Tests.Agent;

public sealed class AgentGoldenScenarioTests : IClassFixture<ApiTestFactory>
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly string[] _inspirationHints = ["cozy", "bright", "scandinavian"];

    private readonly ApiTestFactory _factory;
    private readonly AgUiSseTestClient _sseClient;

    public AgentGoldenScenarioTests(ApiTestFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
        _sseClient = new AgUiSseTestClient(factory.CreateClient());
    }

    [Fact]
    public async Task Scenario1VibeSearchAndOutdatedExclusionInGheorgheni()
    {
        AgUiSseRunTrace trace = await _sseClient.RunAsync(new AgUiRunInputDto(
            ThreadId: "golden-1",
            RunId: "run-golden-1",
            State: null,
            Messages: [new AgUiMessageItem("m1", "user", JsonSerializer.SerializeToElement("Vreau un apartament luminos și cozy în Gheorgheni, fără mobilă de bunică"))],
            Tools: null,
            Context: null,
            ForwardedProps: null));

        trace.AssertProtocolIntegrity();
        trace.ValidateA2UiPayloads();

        Assert.Contains(CozyNestToolNames.SearchProperties, trace.ExtractToolCallNames());

        AgUiSharedStateItem snapshot = trace.ExtractSnapshot();
        Assert.NotEmpty(snapshot.Listings);
        Assert.All(snapshot.Listings, listing =>
        {
            Assert.Equal("gheorgheni", listing.NeighborhoodId);
            Assert.DoesNotContain("outdated-furniture", listing.VibeTags);
        });

        Assert.Contains(trace.ExtractA2UiPayloads(), p => p.GetProperty("type").GetString() == "QuickChips");
    }

    [Fact]
    public async Task Scenario2BidirectionalUiToAgentStateRespectsMaxPriceAndRejectedTrapId()
    {
        const string trapId = "prop-cj-09";
        var incomingState = new AgUiSharedStateItem(
            Mode: ListingModes.Rent,
            Filters: new PropertyFilterQuery(Mode: ListingModes.Rent, MaxPrice: 750m, ExcludeIds: [trapId]),
            Listings: [],
            FavoriteIds: [],
            RejectedIds: [trapId],
            SelectedPropertyId: null,
            ComparisonIds: [],
            ActiveView: "grid",
            QuickChips: [],
            ActiveAnalysis: null,
            ActiveComparison: null,
            HighlightedRedFlagPropertyId: null);

        AgUiSseRunTrace trace = await _sseClient.RunAsync(new AgUiRunInputDto(
            ThreadId: "golden-2",
            RunId: "run-golden-2",
            State: JsonSerializer.SerializeToElement(incomingState, _jsonOptions),
            Messages: [new AgUiMessageItem("m1", "user", JsonSerializer.SerializeToElement("Ce îmi recomanzi acum?"))],
            Tools: null,
            Context: null,
            ForwardedProps: null));

        trace.AssertProtocolIntegrity();
        trace.ValidateA2UiPayloads();

        AgUiSharedStateItem snapshot = trace.ExtractSnapshot();
        Assert.NotEmpty(snapshot.Listings);
        Assert.DoesNotContain(snapshot.Listings, p => p.Id == trapId);
        Assert.All(snapshot.Listings, p =>
        {
            Assert.Equal(ListingModes.Rent, p.Mode);
            Assert.True(p.Price <= 750m, $"Listing '{p.Id}' priced at {p.Price} exceeded maxPrice 750.");
        });

        foreach (JsonElement recCard in trace.ExtractA2UiPayloads().Where(p => p.GetProperty("type").GetString() == "RecommendedPropertiesCard"))
        {
            foreach (JsonElement item in recCard.GetProperty("items").EnumerateArray())
            {
                Assert.NotEqual(trapId, item.GetProperty("id").GetString());
            }
        }
    }

    [Fact]
    public async Task Scenario3GroundTruthMathParityMatchesFairPriceAndTrueCostServicesExactly()
    {
        const string propertyId = "prop-cj-03";
        var incomingState = new AgUiSharedStateItem(
            Mode: ListingModes.Rent,
            Filters: new PropertyFilterQuery(Mode: ListingModes.Rent),
            Listings: [],
            FavoriteIds: [],
            RejectedIds: [],
            SelectedPropertyId: propertyId,
            ComparisonIds: [],
            ActiveView: "detail",
            QuickChips: [],
            ActiveAnalysis: null,
            ActiveComparison: null,
            HighlightedRedFlagPropertyId: null);

        AgUiSseRunTrace trace = await _sseClient.RunAsync(new AgUiRunInputDto(
            ThreadId: "golden-3",
            RunId: "run-golden-3",
            State: JsonSerializer.SerializeToElement(incomingState, _jsonOptions),
            Messages: [new AgUiMessageItem("m1", "user", JsonSerializer.SerializeToElement("Analizează prețul și costurile de iarnă"))],
            Tools: null,
            Context: null,
            ForwardedProps: null));

        trace.AssertProtocolIntegrity();
        trace.ValidateA2UiPayloads();
        Assert.Contains(CozyNestToolNames.AnalyzePropertyPricing, trace.ExtractToolCallNames());

        using IServiceScope scope = _factory.Services.CreateScope();
        IPropertyRepository propRepo = scope.ServiceProvider.GetRequiredService<IPropertyRepository>();
        INeighborhoodRepository nbRepo = scope.ServiceProvider.GetRequiredService<INeighborhoodRepository>();
        IFairPriceService fairPriceService = scope.ServiceProvider.GetRequiredService<IFairPriceService>();
        ITrueCostService trueCostService = scope.ServiceProvider.GetRequiredService<ITrueCostService>();

        PropertyListing? listing = await propRepo.GetByIdAsync(propertyId);
        Assert.NotNull(listing);
        Neighborhood? neighborhood = await nbRepo.GetByIdAsync(listing.NeighborhoodId);
        Assert.NotNull(neighborhood);

        FairPriceAnalysisDto expectedFair = fairPriceService.Analyze(listing, neighborhood);
        TrueCostBreakdownDto expectedCost = trueCostService.Calculate(listing, neighborhood);

        JsonElement fairCard = Assert.Single(trace.ExtractA2UiPayloads(), p => p.GetProperty("type").GetString() == "FairPriceCard");
        FairPriceAnalysisDto? emittedFair = fairCard.GetProperty("analysis").Deserialize<FairPriceAnalysisDto>(_jsonOptions);
        Assert.NotNull(emittedFair);

        Assert.Equal(expectedFair.ListingPrice, emittedFair.ListingPrice);
        Assert.Equal(expectedFair.PricePerSqm, emittedFair.PricePerSqm);
        Assert.Equal(expectedFair.NeighborhoodMedianPerSqm, emittedFair.NeighborhoodMedianPerSqm);
        Assert.Equal(expectedFair.ExpectedFairPrice, emittedFair.ExpectedFairPrice);
        Assert.Equal(expectedFair.DeltaPercent, emittedFair.DeltaPercent);
        Assert.Equal(expectedFair.SuggestedNegotiationTarget, emittedFair.SuggestedNegotiationTarget);
        Assert.Equal(expectedFair.Verdict, emittedFair.Verdict);

        JsonElement costCard = Assert.Single(trace.ExtractA2UiPayloads(), p => p.GetProperty("type").GetString() == "TrueCostCard");
        TrueCostBreakdownDto? emittedCost = costCard.GetProperty("breakdown").Deserialize<TrueCostBreakdownDto>(_jsonOptions);
        Assert.NotNull(emittedCost);

        Assert.Equal(expectedCost.MonthlyRent, emittedCost.MonthlyRent);
        Assert.Equal(expectedCost.EstimatedWinterUtilities, emittedCost.EstimatedWinterUtilities);
        Assert.Equal(expectedCost.TotalMonthlyRentCost, emittedCost.TotalMonthlyRentCost);
        Assert.Equal(expectedCost.Deposit, emittedCost.Deposit);
        Assert.Equal(expectedCost.AgencyFee, emittedCost.AgencyFee);
        Assert.Equal(expectedCost.UpfrontMoveInCost, emittedCost.UpfrontMoveInCost);
        Assert.Equal(expectedCost.PricePerSqm, emittedCost.PricePerSqm);
        Assert.Equal(expectedCost.EstimatedRenovationCost, emittedCost.EstimatedRenovationCost);
        Assert.Equal(expectedCost.DevelopmentPotentialScore, emittedCost.DevelopmentPotentialScore);
    }

    [Fact]
    public async Task Scenario4FavoritesComparisonEmitsPropertyComparatorAndTriggersOpenComparisonView()
    {
        var incomingState = new AgUiSharedStateItem(
            Mode: ListingModes.Rent,
            Filters: new PropertyFilterQuery(Mode: ListingModes.Rent),
            Listings: [],
            FavoriteIds: ["prop-cj-01", "prop-cj-02"],
            RejectedIds: [],
            SelectedPropertyId: null,
            ComparisonIds: [],
            ActiveView: "grid",
            QuickChips: [],
            ActiveAnalysis: null,
            ActiveComparison: null,
            HighlightedRedFlagPropertyId: null);

        AgUiSseRunTrace trace = await _sseClient.RunAsync(new AgUiRunInputDto(
            ThreadId: "golden-4",
            RunId: "run-golden-4",
            State: JsonSerializer.SerializeToElement(incomingState, _jsonOptions),
            Messages: [new AgUiMessageItem("m1", "user", JsonSerializer.SerializeToElement("Compară favoritele"))],
            Tools: null,
            Context: null,
            ForwardedProps: null));

        trace.AssertProtocolIntegrity();
        trace.ValidateA2UiPayloads();

        IReadOnlyList<string> tools = trace.ExtractToolCallNames();
        Assert.Contains(CozyNestToolNames.CompareProperties, tools);
        Assert.Contains(CozyNestToolNames.FrontendOpenComparisonView, tools);

        JsonElement comparator = Assert.Single(trace.ExtractA2UiPayloads(), p => p.GetProperty("type").GetString() == "PropertyComparator");
        PropertyComparisonResponseDto? parsed = comparator.GetProperty("comparison").Deserialize<PropertyComparisonResponseDto>(_jsonOptions);
        Assert.NotNull(parsed);
        Assert.Equal(2, parsed.Items.Count);
        Assert.Contains(parsed.Items, i => i.Property.Id == "prop-cj-01");
        Assert.Contains(parsed.Items, i => i.Property.Id == "prop-cj-02");
    }

    [Fact]
    public async Task Scenario5ViewingPromptsNeverEmitInterruptOrBookingForm()
    {
        var incomingState = new AgUiSharedStateItem(
            Mode: ListingModes.Rent,
            Filters: new PropertyFilterQuery(Mode: ListingModes.Rent),
            Listings: [],
            FavoriteIds: [],
            RejectedIds: [],
            SelectedPropertyId: "prop-cj-03",
            ComparisonIds: [],
            ActiveView: "detail",
            QuickChips: [],
            ActiveAnalysis: null,
            ActiveComparison: null,
            HighlightedRedFlagPropertyId: null);

        AgUiSseRunTrace trace = await _sseClient.RunAsync(new AgUiRunInputDto(
            ThreadId: "golden-5",
            RunId: "run-golden-5",
            State: JsonSerializer.SerializeToElement(incomingState, _jsonOptions),
            Messages: [new AgUiMessageItem("m1", "user", JsonSerializer.SerializeToElement("Programează vizionare mâine la 18:00"))],
            Tools: null,
            Context: null,
            ForwardedProps: null));

        trace.AssertProtocolIntegrity();
        trace.ValidateA2UiPayloads();

        Assert.DoesNotContain(trace.Events, e => e.Type == "INTERRUPT");
        Assert.DoesNotContain(trace.ExtractA2UiPayloads(), p => p.GetProperty("type").GetString() == "ViewingConfirmationForm");
        Assert.Equal("success", trace.Events[^1].Outcome?.Type);
    }

    [Fact]
    public async Task Scenario6PhotoInspirationFlowExtractsVibesAndUpdatesListingsViaSearchProperties()
    {
        string base64Image = "data:image/jpeg;base64," + Convert.ToBase64String([0xFF, 0xD8, 0xFF, 0xE0]);

        AgUiSseRunTrace trace = await _sseClient.RunAsync(new AgUiRunInputDto(
            ThreadId: "golden-6",
            RunId: "run-golden-6",
            State: null,
            Messages: [new AgUiMessageItem("m1", "user", JsonSerializer.SerializeToElement("Caut apartamente ca în poza mea de inspirație"))],
            Tools: null,
            Context: null,
            ForwardedProps: JsonSerializer.SerializeToElement(new
            {
                inspirationImage = base64Image,
                inspirationVibeHints = _inspirationHints,
            }, _jsonOptions)));

        trace.AssertProtocolIntegrity();
        trace.ValidateA2UiPayloads();

        Assert.Contains(CozyNestToolNames.SearchProperties, trace.ExtractToolCallNames());
        Assert.Contains(CozyNestToolNames.FrontendUpdateFilters, trace.ExtractToolCallNames());

        AgUiSharedStateItem snapshot = trace.ExtractSnapshot();
        Assert.NotEmpty(snapshot.Listings);
        Assert.NotNull(snapshot.Filters.VibeTags);
        Assert.Contains("cozy", snapshot.Filters.VibeTags);
        Assert.Contains(trace.ExtractA2UiPayloads(), p => p.GetProperty("type").GetString() == "RecommendedPropertiesCard");
    }

    [Fact]
    public async Task Scenario7ImpossibleBudgetGuardrailReturnsEmptyListWithCompromiseSuggestion()
    {
        AgUiSseRunTrace trace = await _sseClient.RunAsync(new AgUiRunInputDto(
            ThreadId: "golden-7",
            RunId: "run-golden-7",
            State: null,
            Messages: [new AgUiMessageItem("m1", "user", JsonSerializer.SerializeToElement("Caut apartament cu 50 EUR în Centru"))],
            Tools: null,
            Context: null,
            ForwardedProps: null));

        trace.AssertProtocolIntegrity();
        trace.ValidateA2UiPayloads();

        AgUiSharedStateItem snapshot = trace.ExtractSnapshot();
        Assert.Empty(snapshot.Listings);
        Assert.Equal("centru", snapshot.Filters.NeighborhoodId);
        Assert.Equal(50m, snapshot.Filters.MaxPrice);

        string reply = trace.ExtractAssistantReply();
        Assert.Contains("50", reply, StringComparison.Ordinal);
        Assert.Contains("Compromis", reply, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(trace.ExtractA2UiPayloads(), p => p.GetProperty("type").GetString() == "RecommendedPropertiesCard");
        Assert.Contains(trace.ExtractA2UiPayloads(), p => p.GetProperty("type").GetString() == "QuickChips");
    }
}
