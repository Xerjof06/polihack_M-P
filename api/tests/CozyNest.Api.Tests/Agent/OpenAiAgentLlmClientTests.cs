using System.Text.Json;

using CozyNest.Application.Agent;
using CozyNest.Application.RealEstate;
using CozyNest.Domain.RealEstate;
using CozyNest.Infrastructure.Ai;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

using OpenAI.Chat;

namespace CozyNest.Api.Tests.Agent;

public sealed class OpenAiAgentLlmClientTests
{
    private static readonly JsonSerializerOptions _webJsonOptions = new(JsonSerializerDefaults.Web);
    [Fact]
    public void TryCreateImagePartParsesBase64DataUrl()
    {
        string base64Jpeg = "data:image/jpeg;base64," + Convert.ToBase64String([0xFF, 0xD8, 0xFF, 0xE0]);

        bool parsed = OpenAiImagePartParser.TryCreateImagePart(base64Jpeg, out ChatMessageContentPart? part);

        Assert.True(parsed);
        Assert.NotNull(part);
        Assert.Equal(ChatMessageContentPartKind.Image, part.Kind);
    }

    [Fact]
    public void TryCreateImagePartAcceptsHttpsImageUrl()
    {
        bool parsed = OpenAiImagePartParser.TryCreateImagePart("https://example.com/living-room.jpg", out ChatMessageContentPart? part);

        Assert.True(parsed);
        Assert.NotNull(part);
        Assert.Equal(ChatMessageContentPartKind.Image, part.Kind);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-valid-image")]
    [InlineData("ftp://example.com/image.jpg")]
    [InlineData("data:text/plain;base64,SGVsbG8=")]
    [InlineData("data:image/jpeg;base64,!!!not-base64!!!")]
    [InlineData("data:image/png;base64,")]
    public void TryCreateImagePartRejectsMalformedOrUnsupportedInputs(string? input)
    {
        bool parsed = OpenAiImagePartParser.TryCreateImagePart(input, out ChatMessageContentPart? part);

        Assert.False(parsed);
        Assert.Null(part);
    }

    [Fact]
    public async Task CompleteTurnReturnsNullWhenApiKeyIsPlaceholder()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["OpenAI:ApiKey"] = "your_openai_api_key_here",
            })
            .Build();

        var client = new OpenAiAgentLlmClient(configuration, NullLogger<OpenAiAgentLlmClient>.Instance);
        var state = new AgUiSharedStateItem(
            Mode: ListingModes.All,
            Filters: new PropertyFilterQuery(Mode: ListingModes.All),
            Listings: [],
            FavoriteIds: [],
            RejectedIds: [],
            SelectedPropertyId: null,
            ComparisonIds: [],
            ActiveView: "grid",
            QuickChips: [],
            ActiveAnalysis: null,
            ActiveComparison: null,
            HighlightedRedFlagPropertyId: null);

        AgentTurnResult? result = await client.CompleteTurnAsync(
            "Caută apartament cozy",
            null,
            state,
            new NoOpTools());

        Assert.Null(result);
        Assert.Equal("Fallback", client.ActiveProvider);
    }

    [Fact]
    public void GeminiApiKeySelectsGeminiProviderDefaultFlashModelAndGoogleOpenAiEndpoint()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Gemini:ApiKey"] = "AIzaSyTestFakeKey1234567890",
                ["OpenAI:ApiKey"] = string.Empty,
            })
            .Build();

        var client = new OpenAiAgentLlmClient(configuration, NullLogger<OpenAiAgentLlmClient>.Instance);

        Assert.Equal("Gemini", client.ActiveProvider);
        Assert.Equal("gemini-3.5-flash-lite", client.ActiveModel);
        Assert.Equal("https://generativelanguage.googleapis.com/v1beta/openai/", client.ActiveEndpoint?.ToString());
    }

    [Fact]
    public async Task GeminiPlaceholderKeyFallsBackCleanly()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Gemini:ApiKey"] = "your_gemini_api_key_here",
                ["OpenAI:ApiKey"] = string.Empty,
            })
            .Build();

        var client = new OpenAiAgentLlmClient(configuration, NullLogger<OpenAiAgentLlmClient>.Instance);
        var state = new AgUiSharedStateItem(
            Mode: ListingModes.All,
            Filters: new PropertyFilterQuery(Mode: ListingModes.All),
            Listings: [],
            FavoriteIds: [],
            RejectedIds: [],
            SelectedPropertyId: null,
            ComparisonIds: [],
            ActiveView: "grid",
            QuickChips: [],
            ActiveAnalysis: null,
            ActiveComparison: null,
            HighlightedRedFlagPropertyId: null);

        AgentTurnResult? result = await client.CompleteTurnAsync("Caută apartament", null, state, new NoOpTools());

        Assert.Null(result);
        Assert.Equal("Fallback", client.ActiveProvider);
    }

    [Fact]
    public void OpenAiKeyUsedWhenGeminiKeyIsEmpty()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Gemini:ApiKey"] = string.Empty,
                ["OpenAI:ApiKey"] = "sk-test-fake-key-12345",
            })
            .Build();

        var client = new OpenAiAgentLlmClient(configuration, NullLogger<OpenAiAgentLlmClient>.Instance);

        Assert.Equal("OpenAI", client.ActiveProvider);
        Assert.Equal("gpt-4o-mini", client.ActiveModel);
        Assert.Null(client.ActiveEndpoint);
    }

    [Fact]
    public void MergeFiltersResetClearsStaleFieldsAndPreservesExcludes()
    {
        var previous = new PropertyFilterQuery(
            Mode: ListingModes.Rent,
            MaxPrice: 900m,
            Rooms: 3,
            NeighborhoodId: "gheorgheni",
            SearchQuery: "periferie",
            BathroomWindowOnly: true,
            Limit: 5);

        string argsJson = """{"mode":"rent","maxPrice":700,"limit":3,"resetFilters":true}""";
        using JsonDocument doc = JsonDocument.Parse(argsJson);
        PropertyFilterQuery? requested = JsonSerializer.Deserialize<PropertyFilterQuery>(argsJson, _webJsonOptions);

        PropertyFilterQuery merged = OpenAiAgentLlmClient.MergeFilters(
            previous,
            requested,
            doc.RootElement,
            ListingModes.Rent,
            ["prop-cj-09"],
            resetFilters: true);

        Assert.Equal(ListingModes.Rent, merged.Mode);
        Assert.Equal(700m, merged.MaxPrice);
        Assert.Null(merged.Rooms);
        Assert.Null(merged.NeighborhoodId);
        Assert.Null(merged.SearchQuery);
        Assert.False(merged.BathroomWindowOnly);
        Assert.Equal(3, merged.Limit);
        Assert.Equal(["prop-cj-09"], merged.ExcludeIds);
    }

    [Fact]
    public void MergeFiltersInfersRentModeForRentScaleMaxPriceAndNeverCarriesPreviousLimit()
    {
        var previous = new PropertyFilterQuery(
            Mode: ListingModes.All,
            Limit: 3);

        string argsJson = """{"mode":"all","maxPrice":800,"bathroomWindowOnly":true}""";
        using JsonDocument doc = JsonDocument.Parse(argsJson);
        PropertyFilterQuery? requested = JsonSerializer.Deserialize<PropertyFilterQuery>(argsJson, _webJsonOptions);

        PropertyFilterQuery merged = OpenAiAgentLlmClient.MergeFilters(
            previous,
            requested,
            doc.RootElement,
            ListingModes.All,
            []);

        Assert.Equal(ListingModes.Rent, merged.Mode);
        Assert.Equal(800m, merged.MaxPrice);
        Assert.True(merged.BathroomWindowOnly);
        Assert.Null(merged.Limit);
    }

    [Fact]
    public void MergeFiltersExtractsLimitAndMinPriceFromPromptWhenLlmOmitsThem()
    {
        var previous = new PropertyFilterQuery(Mode: ListingModes.All);
        string argsJson = """{"mode":"rent","maxPrice":500,"searchQuery":"Cluj-Napoca","resetFilters":true}""";
        using JsonDocument doc = JsonDocument.Parse(argsJson);
        PropertyFilterQuery? requested = JsonSerializer.Deserialize<PropertyFilterQuery>(argsJson, _webJsonOptions);

        PropertyFilterQuery merged = OpenAiAgentLlmClient.MergeFilters(
            previous,
            requested,
            doc.RootElement,
            ListingModes.All,
            [],
            resetFilters: true,
            userPrompt: "vreau sa mi gasesti 2 apartamente care sunt date in chirie din cluj si pretul sa fie intre 400 si 500 de euro");

        Assert.Equal(2, merged.Limit);
        Assert.Equal(400m, merged.MinPrice);
        Assert.Equal(500m, merged.MaxPrice);
    }

    [Fact]
    public void MergeFiltersHandlesWordLimitsRonConversionDashRangesAndNegationGuards()
    {
        var previous = new PropertyFilterQuery(Mode: ListingModes.All);
        string ronArgsJson = """{"mode":"rent","maxPrice":2500,"resetFilters":true}""";
        using JsonDocument ronDoc = JsonDocument.Parse(ronArgsJson);
        PropertyFilterQuery? ronRequested = JsonSerializer.Deserialize<PropertyFilterQuery>(ronArgsJson, _webJsonOptions);

        PropertyFilterQuery ronMerged = OpenAiAgentLlmClient.MergeFilters(
            previous,
            ronRequested,
            ronDoc.RootElement,
            ListingModes.All,
            [],
            resetFilters: true,
            userPrompt: "vreau două apartamente de chirie sub 2500 lei, cu lift, fără parter, fără capcane, peste 50 mp");

        Assert.Equal(2, ronMerged.Limit);
        Assert.Equal(500m, ronMerged.MaxPrice);
        Assert.Equal(50, ronMerged.MinSqm);
        Assert.True(ronMerged.HasElevatorOnly);
        Assert.True(ronMerged.ExcludeGroundFloor);
        Assert.True(ronMerged.ExcludeRedFlags);

        string rangeArgsJson = """{"mode":"rent","resetFilters":true}""";
        using JsonDocument rangeDoc = JsonDocument.Parse(rangeArgsJson);
        PropertyFilterQuery? rangeRequested = JsonSerializer.Deserialize<PropertyFilterQuery>(rangeArgsJson, _webJsonOptions);

        PropertyFilterQuery rangeMerged = OpenAiAgentLlmClient.MergeFilters(
            previous,
            rangeRequested,
            rangeDoc.RootElement,
            ListingModes.All,
            [],
            resetFilters: true,
            userPrompt: "arată-mi trei chirii 2000-3000 RON");

        Assert.Equal(3, rangeMerged.Limit);
        Assert.Equal(400m, rangeMerged.MinPrice);
        Assert.Equal(600m, rangeMerged.MaxPrice);
    }

    private sealed class NoOpTools : ICozyNestAgentTools
    {
        public Task<IReadOnlyList<PropertyResponseDto>> SearchProperties(PropertyFilterQuery query, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PropertyResponseDto>>([]);

        public Task<PropertyAnalysisResponseDto?> AnalyzePropertyPricing(string propertyId, CancellationToken cancellationToken = default) =>
            Task.FromResult<PropertyAnalysisResponseDto?>(null);

        public Task<NeighborhoodResponseDto?> GetNeighborhoodInsights(string neighborhoodId, CancellationToken cancellationToken = default) =>
            Task.FromResult<NeighborhoodResponseDto?>(null);

        public Task<PropertyComparisonResponseDto?> CompareProperties(IReadOnlyList<string> propertyIds, CancellationToken cancellationToken = default) =>
            Task.FromResult<PropertyComparisonResponseDto?>(null);
    }
}

