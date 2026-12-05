using System.Text.Json;

using CozyNest.Application.Agent;
using CozyNest.Application.RealEstate;
using CozyNest.Domain.RealEstate;

using Microsoft.Extensions.Logging.Abstractions;

namespace CozyNest.Application.Tests.Agent;

public sealed class CozyNestAgentOrchestratorTests
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly string[] _visionHints = ["cozy", "modern"];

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

    [Fact]
    public async Task SearchStreamsValidAgUiOrderWithInlineA2UiCardsAndStateDelta()
    {
        var tools = new StubAgentTools();
        var orchestrator = new CozyNestAgentOrchestrator(
            tools,
            new StubViewingService(),
            new NullLlmClient(),
            NullLogger<CozyNestAgentOrchestrator>.Instance);

        var initialState = new AgUiSharedStateItem(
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

        var input = new AgUiRunInputDto(
            ThreadId: "thread-order",
            RunId: "run-order",
            State: JsonSerializer.SerializeToElement(initialState, _jsonOptions),
            Messages: [new AgUiMessageItem("m1", "user", JsonSerializer.SerializeToElement("Vreau un apartament de 2 camere de închiriat în Gheorgheni, mobilat modern"))],
            Tools: null,
            Context: null,
            ForwardedProps: null);

        List<AgUiStreamEvent> events = [];

        await foreach (AgUiStreamEvent ev in orchestrator.RunAsync(input))
        {
            events.Add(ev);
        }

        int runStartedIndex = events.FindIndex(e => e.Type == "RUN_STARTED");
        int lastStepIndex = events.FindLastIndex(e => e.Type is "STEP_STARTED" or "STEP_FINISHED");
        int firstToolIndex = events.FindIndex(e => e.Type == "TOOL_CALL_START");
        int lastToolIndex = events.FindLastIndex(e => e.Type is "TOOL_CALL_START" or "TOOL_CALL_ARGS" or "TOOL_CALL_END" or "TOOL_CALL_RESULT");
        int stateDeltaIndex = events.FindIndex(e => e.Type == "STATE_DELTA");
        int stateSnapshotIndex = events.FindIndex(e => e.Type == "STATE_SNAPSHOT");
        int firstCustomIndex = events.FindIndex(e => e.Type == "CUSTOM");
        int firstTextIndex = events.FindIndex(e => e.Type == "TEXT_MESSAGE_START");
        int lastTextIndex = events.FindLastIndex(e => e.Type == "TEXT_MESSAGE_END");
        int runFinishedIndex = events.FindIndex(e => e.Type == "RUN_FINISHED");

        Assert.Equal(0, runStartedIndex);
        Assert.True(lastStepIndex > runStartedIndex);
        Assert.True(firstToolIndex > lastStepIndex);
        Assert.True(stateDeltaIndex > lastToolIndex);
        Assert.True(stateSnapshotIndex > stateDeltaIndex);
        Assert.True(firstCustomIndex > stateSnapshotIndex);
        Assert.True(firstTextIndex > firstCustomIndex);
        Assert.True(runFinishedIndex > lastTextIndex);

        AgUiStreamEvent deltaEvent = events[stateDeltaIndex];
        IReadOnlyList<JsonPatchOperationItem> patchOps = Assert.IsAssignableFrom<IReadOnlyList<JsonPatchOperationItem>>(deltaEvent.Delta);
        Assert.NotEmpty(patchOps);
        Assert.All(patchOps, op =>
        {
            Assert.True(op.Op is "add" or "replace" or "remove");
            Assert.StartsWith("/", op.Path, StringComparison.Ordinal);
        });

        List<JsonElement> a2uiPayloads =
        [
            .. events
                .Where(e => e.Type == "CUSTOM" && e.Name == "a2ui")
                .Select(e => JsonSerializer.SerializeToElement(e.Value, _jsonOptions)),
        ];

        Assert.Contains(a2uiPayloads, p => p.GetProperty("type").GetString() == "RecommendedPropertiesCard");
        Assert.Contains(a2uiPayloads, p => p.GetProperty("type").GetString() == "PreferenceQuestionCard");
        Assert.Contains(a2uiPayloads, p => p.GetProperty("type").GetString() == "QuickChips");

        JsonElement prefCard = a2uiPayloads.First(p => p.GetProperty("type").GetString() == "PreferenceQuestionCard");
        Assert.False(string.IsNullOrWhiteSpace(prefCard.GetProperty("questionId").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(prefCard.GetProperty("question").GetString()));
        Assert.NotEmpty(prefCard.GetProperty("options").EnumerateArray());

        JsonElement recommendations = a2uiPayloads.First(p => p.GetProperty("type").GetString() == "RecommendedPropertiesCard");
        Assert.False(string.IsNullOrWhiteSpace(recommendations.GetProperty("heading").GetString()));
        JsonElement firstCard = recommendations.GetProperty("items")[0];
        Assert.Equal("prop-cj-01", firstCard.GetProperty("id").GetString());
        Assert.Equal("Gheorgheni", firstCard.GetProperty("neighborhoodName").GetString());
        Assert.Equal("Mobilat modern", firstCard.GetProperty("highlight").GetString());
        Assert.Equal("rent", firstCard.GetProperty("mode").GetString());
        Assert.Equal(620m, firstCard.GetProperty("price").GetDecimal());
        Assert.False(string.IsNullOrWhiteSpace(firstCard.GetProperty("imageUrl").GetString()));

        string reply = string.Concat(events.Where(e => e.Type == "TEXT_MESSAGE_CONTENT").Select(e => e.Delta));
        Assert.True(reply.Length is > 0 and < 180);
    }

    [Fact]
    public async Task ViewingRequestEmitsHitlInterruptWithoutSavingThenPersistsOnConfirmation()
    {
        var tools = new StubAgentTools();
        var viewingService = new StubViewingService();
        var orchestrator = new CozyNestAgentOrchestrator(
            tools,
            viewingService,
            new NullLlmClient(),
            NullLogger<CozyNestAgentOrchestrator>.Instance);

        var initialState = new AgUiSharedStateItem(
            Mode: ListingModes.Rent,
            Filters: new PropertyFilterQuery(Mode: ListingModes.Rent),
            Listings: [],
            FavoriteIds: [],
            RejectedIds: [],
            SelectedPropertyId: "prop-cj-01",
            ComparisonIds: [],
            ActiveView: "detail",
            ScheduledViewings: [],
            QuickChips: [],
            ActiveAnalysis: null,
            ActiveComparison: null,
            HighlightedRedFlagPropertyId: null,
            PendingViewingDraft: null);

        var requestInput = new AgUiRunInputDto(
            ThreadId: "thread-hitl",
            RunId: "run-hitl-1",
            State: JsonSerializer.SerializeToElement(initialState, _jsonOptions),
            Messages: [new AgUiMessageItem("m1", "user", JsonSerializer.SerializeToElement("Programează vizionare"))],
            Tools: null,
            Context: null,
            ForwardedProps: null);

        List<AgUiStreamEvent> turn1Events = [];

        await foreach (AgUiStreamEvent ev in orchestrator.RunAsync(requestInput))
        {
            turn1Events.Add(ev);
        }

        Assert.Empty(viewingService.CreatedViewings);

        AgUiStreamEvent interruptEvent = Assert.Single(turn1Events, e => e.Type == "INTERRUPT");
        Assert.Equal("human_approval", interruptEvent.Reason);

        AgUiStreamEvent runFinished1 = Assert.Single(turn1Events, e => e.Type == "RUN_FINISHED");
        Assert.Equal("interrupt", runFinished1.Outcome);

        AgUiStreamEvent snapshot1Event = Assert.Single(turn1Events, e => e.Type == "STATE_SNAPSHOT");
        AgUiSharedStateItem snapshot1 = Assert.IsType<AgUiSharedStateItem>(snapshot1Event.Snapshot);
        Assert.NotNull(snapshot1.PendingViewingDraft);

        var confirmInput = new AgUiRunInputDto(
            ThreadId: "thread-hitl",
            RunId: "run-hitl-2",
            State: JsonSerializer.SerializeToElement(snapshot1, _jsonOptions),
            Messages: [new AgUiMessageItem("tool-1", "tool", JsonSerializer.SerializeToElement(new { approved = true }, _jsonOptions), ToolCallId: "client-1")],
            Tools: null,
            Context: null,
            ForwardedProps: null);

        List<AgUiStreamEvent> turn2Events = [];

        await foreach (AgUiStreamEvent ev in orchestrator.RunAsync(confirmInput))
        {
            turn2Events.Add(ev);
        }

        ViewingRequestResponseDto created = Assert.Single(viewingService.CreatedViewings);
        Assert.Equal("prop-cj-01", created.PropertyId);
        Assert.Equal(ViewingStatuses.Confirmed, created.Status);

        AgUiStreamEvent snapshot2Event = Assert.Single(turn2Events, e => e.Type == "STATE_SNAPSHOT");
        AgUiSharedStateItem snapshot2 = Assert.IsType<AgUiSharedStateItem>(snapshot2Event.Snapshot);
        Assert.Null(snapshot2.PendingViewingDraft);
        Assert.Contains(snapshot2.ScheduledViewings, v => v.Id == created.Id && v.Status == ViewingStatuses.Confirmed);

        AgUiStreamEvent delta2Event = Assert.Single(turn2Events, e => e.Type == "STATE_DELTA");
        IReadOnlyList<JsonPatchOperationItem> delta2 = Assert.IsAssignableFrom<IReadOnlyList<JsonPatchOperationItem>>(delta2Event.Delta);
        Assert.Contains(delta2, op => op.Op == "remove" && op.Path == "/pendingViewingDraft");

        AgUiStreamEvent runFinished2 = Assert.Single(turn2Events, e => e.Type == "RUN_FINISHED");
        Assert.Equal("success", runFinished2.Outcome);
    }

    [Fact]
    public async Task Base64InspirationImageProducesRecommendedCardsAndQuickChips()
    {
        var tools = new StubAgentTools();
        var orchestrator = new CozyNestAgentOrchestrator(
            tools,
            new StubViewingService(),
            new NullLlmClient(),
            NullLogger<CozyNestAgentOrchestrator>.Instance);

        string base64Image = "data:image/jpeg;base64," + Convert.ToBase64String([0xFF, 0xD8, 0xFF, 0xE0]);

        var input = new AgUiRunInputDto(
            ThreadId: "thread-vision",
            RunId: "run-vision",
            State: null,
            Messages: [new AgUiMessageItem("m1", "user", JsonSerializer.SerializeToElement("Caută ceva similar cu poza"))],
            Tools: null,
            Context: null,
            ForwardedProps: JsonSerializer.SerializeToElement(new
            {
                inspirationImage = base64Image,
                inspirationVibeHints = _visionHints,
            }, _jsonOptions));

        List<AgUiStreamEvent> events = [];

        await foreach (AgUiStreamEvent ev in orchestrator.RunAsync(input))
        {
            events.Add(ev);
        }

        List<JsonElement> a2uiPayloads =
        [
            .. events
                .Where(e => e.Type == "CUSTOM" && e.Name == "a2ui")
                .Select(e => JsonSerializer.SerializeToElement(e.Value, _jsonOptions)),
        ];

        Assert.Contains(a2uiPayloads, p => p.GetProperty("type").GetString() == "RecommendedPropertiesCard");
        Assert.Contains(a2uiPayloads, p => p.GetProperty("type").GetString() == "PreferenceQuestionCard");
        Assert.Contains(a2uiPayloads, p => p.GetProperty("type").GetString() == "QuickChips");
        Assert.Contains(events, e => e.Type == "TOOL_CALL_START" && e.ToolCallName == CozyNestToolNames.FrontendUpdateFilters);

        string reply = string.Concat(events.Where(e => e.Type == "TEXT_MESSAGE_CONTENT").Select(e => e.Delta));
        Assert.True(reply.Length is > 0 and < 180);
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
        public List<ViewingRequestResponseDto> CreatedViewings { get; } = [];

        public Task<IReadOnlyList<ViewingRequestResponseDto>> GetAll(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ViewingRequestResponseDto>>([.. CreatedViewings]);

        public Task<CozyNest.Application.Errors.Outcome<ViewingRequestResponseDto>> Create(
            CreateViewingRequestDto request,
            CancellationToken cancellationToken = default)
        {
            var created = new ViewingRequestResponseDto(
                Id: Guid.NewGuid(),
                PropertyId: request.PropertyId,
                PropertyTitle: "Apartament scandinav",
                UserId: request.UserId,
                ProposedDateTime: request.ProposedDateTime,
                ProposedPrice: request.ProposedPrice,
                MessageToOwner: request.MessageToOwner,
                Status: ViewingStatuses.Confirmed,
                CreatedAt: DateTimeOffset.UtcNow);

            CreatedViewings.Add(created);

            return Task.FromResult(new CozyNest.Application.Errors.Outcome<ViewingRequestResponseDto>(created));
        }

        public Task ResetAll(CancellationToken cancellationToken = default)
        {
            CreatedViewings.Clear();

            return Task.CompletedTask;
        }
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
                "prop-cj-03",
                "Apartament modern Gheorgheni",
                ListingModes.Rent,
                680m,
                55,
                2,
                2,
                5,
                true,
                2020,
                "gheorgheni",
                "Gheorgheni",
                "Str. Albini 14",
                46.76,
                23.62,
                HeatingTypes.CentralOwn,
                true,
                true,
                true,
                8,
                8,
                ["modern", "cozy"],
                ["https://example.com/1b.jpg"],
                "Modern și liniștit",
                [],
                "Mihai",
                89,
                FairPriceVerdicts.Fair,
                1.0m),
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

        public Task<ViewingBookingDraftItem?> PrepareViewingBooking(string propertyId, DateTimeOffset? proposedDateTime = null, CancellationToken cancellationToken = default)
        {
            PropertyResponseDto? match = _catalog.FirstOrDefault(p => string.Equals(p.Id, propertyId, StringComparison.OrdinalIgnoreCase));

            if (match is null)
            {
                return Task.FromResult<ViewingBookingDraftItem?>(null);
            }

            return Task.FromResult<ViewingBookingDraftItem?>(new ViewingBookingDraftItem(
                PropertyId: match.Id,
                PropertyTitle: match.Title,
                ListingPrice: match.Price,
                SuggestedPrice: 590m,
                ProposedDateTime: proposedDateTime ?? DateTimeOffset.UtcNow.AddDays(1),
                MessageToOwner: "Bună ziua! Doresc o vizionare."));
        }
    }
}
