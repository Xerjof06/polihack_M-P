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
            ScheduledViewings: [],
            QuickChips: [],
            ActiveAnalysis: null,
            ActiveComparison: null,
            HighlightedRedFlagPropertyId: null,
            PendingViewingDraft: null);

        AgentTurnResult? result = await client.CompleteTurnAsync(
            "Caută apartament cozy",
            null,
            state,
            new NoOpTools());

        Assert.Null(result);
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

        public Task<ViewingBookingDraftItem?> PrepareViewingBooking(string propertyId, DateTimeOffset? proposedDateTime = null, CancellationToken cancellationToken = default) =>
            Task.FromResult<ViewingBookingDraftItem?>(null);
    }
}

