using System.Text.Json;

using CozyNest.Application.Agent;
using CozyNest.Application.RealEstate;
using CozyNest.Domain.RealEstate;

using Microsoft.Extensions.Logging.Abstractions;

namespace CozyNest.Application.Tests.Agent;

public sealed class CozyNestAgentOrchestratorTests
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task DeterministicFallbackStreamsAgUiEventsAndUpdatesState()
    {
        var tools = new StubAgentTools();
        var orchestrator = new CozyNestAgentOrchestrator(
            tools,
            new StubViewingService(),
            new NullLlmClient(),
            NullLogger<CozyNestAgentOrchestrator>.Instance);

        var input = new AgUiRunInputDto(
            ThreadId: "thread-1",
            RunId: "run-1",
            State: null,
            Messages: [new AgUiMessageItem("m1", "user", JsonSerializer.SerializeToElement("Caută apartament cozy în Gheorgheni sub 700 EUR"))],
            Tools: null,
            Context: null,
            ForwardedProps: null);

        List<AgUiStreamEvent> events = [];

        await foreach (AgUiStreamEvent ev in orchestrator.RunAsync(input))
        {
            events.Add(ev);
        }

        Assert.Contains(events, e => e.Type == "RUN_STARTED");
        Assert.Contains(events, e => e.Type == "STATE_SNAPSHOT");
        Assert.Contains(events, e => e.Type == "CUSTOM" && e.Name == "a2ui");
        Assert.Contains(events, e => e.Type == "TEXT_MESSAGE_CONTENT");
        Assert.Contains(events, e => e.Type == "RUN_FINISHED");
    }

    [Fact]
    public async Task NullStateHydratesAllModeWithBothRentAndBuyListings()
    {
        var tools = new StubAgentTools();
        var orchestrator = new CozyNestAgentOrchestrator(
            tools,
            new StubViewingService(),
            new NullLlmClient(),
            NullLogger<CozyNestAgentOrchestrator>.Instance);

        var input = new AgUiRunInputDto(
            ThreadId: "thread-all",
            RunId: "run-all",
            State: null,
            Messages: [new AgUiMessageItem("m1", "user", JsonSerializer.SerializeToElement("Arată toate apartamentele"))],
            Tools: null,
            Context: null,
            ForwardedProps: null);

        List<AgUiStreamEvent> events = [];

        await foreach (AgUiStreamEvent ev in orchestrator.RunAsync(input))
        {
            events.Add(ev);
        }

        AgUiStreamEvent snapshotEvent = Assert.Single(events, e => e.Type == "STATE_SNAPSHOT");
        AgUiSharedStateItem snapshot = Assert.IsType<AgUiSharedStateItem>(snapshotEvent.Snapshot);

        Assert.Equal(ListingModes.All, snapshot.Mode);
        Assert.Equal(ListingModes.All, snapshot.Filters.Mode);
        Assert.Contains(snapshot.Listings, p => p.Mode == ListingModes.Rent);
        Assert.Contains(snapshot.Listings, p => p.Mode == ListingModes.Buy);
        Assert.Contains(tools.RecordedQueries, q => q.Mode == ListingModes.All);
    }

    [Fact]
    public async Task RejectedIdsAreExcludedFromHydratedStateAndSubsequentAgentResults()
    {
        var tools = new StubAgentTools();
        var orchestrator = new CozyNestAgentOrchestrator(
            tools,
            new StubViewingService(),
            new NullLlmClient(),
            NullLogger<CozyNestAgentOrchestrator>.Instance);

        var initialState = new AgUiSharedStateItem(
            Mode: ListingModes.Rent,
            Filters: new PropertyFilterQuery(Mode: ListingModes.Rent),
            Listings: [],
            FavoriteIds: ["prop-cj-01", "prop-cj-02"],
            RejectedIds: ["prop-cj-01"],
            SelectedPropertyId: "prop-cj-01",
            ComparisonIds: ["prop-cj-01", "prop-cj-02"],
            ActiveView: "detail",
            ScheduledViewings: [],
            QuickChips: [],
            ActiveAnalysis: null,
            ActiveComparison: null,
            HighlightedRedFlagPropertyId: "prop-cj-01",
            PendingViewingDraft: null);

        var input = new AgUiRunInputDto(
            ThreadId: "thread-reject",
            RunId: "run-reject",
            State: JsonSerializer.SerializeToElement(initialState, _jsonOptions),
            Messages: [new AgUiMessageItem("m1", "user", JsonSerializer.SerializeToElement("Caută apartament modern în Gheorgheni"))],
            Tools: null,
            Context: null,
            ForwardedProps: null);

        List<AgUiStreamEvent> events = [];

        await foreach (AgUiStreamEvent ev in orchestrator.RunAsync(input))
        {
            events.Add(ev);
        }

        AgUiStreamEvent snapshotEvent = Assert.Single(events, e => e.Type == "STATE_SNAPSHOT");
        AgUiSharedStateItem snapshot = Assert.IsType<AgUiSharedStateItem>(snapshotEvent.Snapshot);

        Assert.DoesNotContain(snapshot.Listings, p => p.Id == "prop-cj-01");
        Assert.DoesNotContain("prop-cj-01", snapshot.FavoriteIds);
        Assert.DoesNotContain("prop-cj-01", snapshot.ComparisonIds);
        Assert.Null(snapshot.SelectedPropertyId);
        Assert.Contains("prop-cj-01", snapshot.RejectedIds);
        Assert.All(tools.RecordedQueries, q => Assert.Contains("prop-cj-01", q.ExcludeIds ?? []));
    }

    [Fact]
    public async Task ManualFiltersWithZeroOrOneResultsTriggerConcreteCompromiseProposal()
    {
        var tools = new StubAgentTools();
        var orchestrator = new CozyNestAgentOrchestrator(
            tools,
            new StubViewingService(),
            new NullLlmClient(),
            NullLogger<CozyNestAgentOrchestrator>.Instance);

        var narrowState = new AgUiSharedStateItem(
            Mode: ListingModes.Rent,
            Filters: new PropertyFilterQuery(
                Mode: ListingModes.Rent,
                MaxPrice: 500m,
                NeighborhoodId: "gheorgheni",
                CentralHeatingOnly: true),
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

        var input = new AgUiRunInputDto(
            ThreadId: "thread-compromise",
            RunId: "run-compromise",
            State: JsonSerializer.SerializeToElement(narrowState, _jsonOptions),
            Messages: [new AgUiMessageItem("m1", "user", JsonSerializer.SerializeToElement("Ce opțiuni am acum?"))],
            Tools: null,
            Context: null,
            ForwardedProps: null);

        List<AgUiStreamEvent> events = [];

        await foreach (AgUiStreamEvent ev in orchestrator.RunAsync(input))
        {
            events.Add(ev);
        }

        AgUiStreamEvent snapshotEvent = Assert.Single(events, e => e.Type == "STATE_SNAPSHOT");
        AgUiSharedStateItem snapshot = Assert.IsType<AgUiSharedStateItem>(snapshotEvent.Snapshot);
        string reply = string.Concat(events.Where(e => e.Type == "TEXT_MESSAGE_CONTENT").Select(e => e.Delta));

        Assert.Empty(snapshot.Listings);
        Assert.Contains("500", reply, StringComparison.Ordinal);
        Assert.Contains("Compromis", reply, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(snapshot.QuickChips, chip => chip.Id.StartsWith("chip-compromise", StringComparison.Ordinal));
    }

    private sealed class NullLlmClient : IAgentLlmClient
    {
        public Task<AgentTurnResult?> CompleteTurnAsync(
            string userPrompt,
            string? inspirationImageDataUrl,
            AgUiSharedStateItem currentState,
            ICozyNestAgentTools tools,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<AgentTurnResult?>(null);
    }

    private sealed class StubViewingService : IViewingService
    {
        public Task<IReadOnlyList<ViewingRequestResponseDto>> GetAll(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ViewingRequestResponseDto>>([]);

        public Task<CozyNest.Application.Errors.Outcome<ViewingRequestResponseDto>> Create(
            CreateViewingRequestDto request,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task ResetAll(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class StubAgentTools : ICozyNestAgentTools
    {
        private static readonly IReadOnlyList<PropertyResponseDto> _catalog =
        [
            new(
                "prop-cj-01",
                "Apartament scandinav",
                ListingModes.Rent,
                620m,
                52,
                2,
                3,
                6,
                true,
                2019,
                "gheorgheni",
                "Gheorgheni",
                "Str. Vaida Voevod 58",
                46.77,
                23.62,
                HeatingTypes.CentralOwn,
                true,
                true,
                true,
                9,
                9,
                ["cozy", "scandinavian", "modern"],
                ["https://example.com/1.jpg"],
                "Luminos",
                [],
                "Andreea",
                96,
                FairPriceVerdicts.GreatDeal,
                -8.5m),
            new(
                "prop-cj-02",
                "Apartament luminos Zorilor",
                ListingModes.Rent,
                490m,
                48,
                2,
                2,
                4,
                true,
                2018,
                "zorilor",
                "Zorilor",
                "Str. Observatorului 12",
                46.75,
                23.59,
                HeatingTypes.CentralOwn,
                true,
                false,
                true,
                8,
                8,
                ["cozy", "modern"],
                ["https://example.com/2.jpg"],
                "Modern",
                [],
                "Radu",
                90,
                FairPriceVerdicts.Fair,
                0m),
            new(
                "prop-cj-10",
                "Apartament 3 camere de vânzare",
                ListingModes.Buy,
                145000m,
                70,
                3,
                2,
                5,
                true,
                2020,
                "manastur",
                "Mănăștur",
                "Calea Florești 10",
                46.76,
                23.55,
                HeatingTypes.CentralOwn,
                true,
                true,
                true,
                8,
                8,
                ["modern", "cozy"],
                ["https://example.com/3.jpg"],
                "Spațios",
                [],
                "Elena",
                88,
                FairPriceVerdicts.Fair,
                -1.5m),
        ];

        public List<PropertyFilterQuery> RecordedQueries { get; } = [];

        public Task<IReadOnlyList<PropertyResponseDto>> SearchProperties(
            PropertyFilterQuery query,
            CancellationToken cancellationToken = default)
        {
            RecordedQueries.Add(query);

            IEnumerable<PropertyResponseDto> filtered = _catalog;

            if (!string.IsNullOrWhiteSpace(query.Mode)
                && !string.Equals(query.Mode, ListingModes.All, StringComparison.OrdinalIgnoreCase))
            {
                filtered = filtered.Where(p => string.Equals(p.Mode, query.Mode, StringComparison.OrdinalIgnoreCase));
            }

            if (query.MaxPrice is > 0)
            {
                filtered = filtered.Where(p => p.Price <= query.MaxPrice.Value);
            }

            if (!string.IsNullOrWhiteSpace(query.NeighborhoodId))
            {
                filtered = filtered.Where(p => string.Equals(p.NeighborhoodId, query.NeighborhoodId, StringComparison.OrdinalIgnoreCase));
            }

            if (query.CentralHeatingOnly)
            {
                filtered = filtered.Where(p => string.Equals(p.HeatingType, HeatingTypes.CentralOwn, StringComparison.OrdinalIgnoreCase));
            }

            if (query.ExcludeIds is { Count: > 0 })
            {
                HashSet<string> excluded = query.ExcludeIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
                filtered = filtered.Where(p => !excluded.Contains(p.Id));
            }

            return Task.FromResult<IReadOnlyList<PropertyResponseDto>>([.. filtered]);
        }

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
