using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using CozyNest.Api.Tests.Infrastructure;
using CozyNest.Application.Agent;
using CozyNest.Application.RealEstate;
using CozyNest.Domain.RealEstate;

namespace CozyNest.Api.Tests.Agent;

public sealed class AgentAgUiEndpointTests : IClassFixture<ApiTestFactory>
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly string[] _visionHints = ["cozy", "modern"];

    private readonly HttpClient _client;

    public AgentAgUiEndpointTests(ApiTestFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task PostAgUiStreamsRequiredSseEvents()
    {
        var input = new AgUiRunInputDto(
            ThreadId: "test-thread",
            RunId: "test-run",
            State: null,
            Messages: [new AgUiMessageItem("msg-1", "user", JsonSerializer.SerializeToElement("Caută chirie cozy cu 2 camere în Gheorgheni"))],
            Tools: null,
            Context: null,
            ForwardedProps: null);

        HttpResponseMessage response = await _client.PostAsJsonAsync("/api/agent/ag-ui", input);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);

        string body = await response.Content.ReadAsStringAsync();

        Assert.Contains("\"type\":\"RUN_STARTED\"", body, StringComparison.Ordinal);
        Assert.Contains("\"type\":\"STATE_SNAPSHOT\"", body, StringComparison.Ordinal);
        Assert.Contains("\"type\":\"TEXT_MESSAGE_CONTENT\"", body, StringComparison.Ordinal);
        Assert.Contains("\"type\":\"RUN_FINISHED\"", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostAgUiWithoutStateHydratesAllModeWithRentAndBuyListings()
    {
        var input = new AgUiRunInputDto(
            ThreadId: "test-all-mode",
            RunId: "run-all-mode",
            State: null,
            Messages: [new AgUiMessageItem("msg-1", "user", JsonSerializer.SerializeToElement("Arată toate apartamentele"))],
            Tools: null,
            Context: null,
            ForwardedProps: null);

        HttpResponseMessage response = await _client.PostAsJsonAsync("/api/agent/ag-ui", input);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        List<AgUiStreamEvent> events = await ReadSseEventsAsync(response);
        AgUiSharedStateItem snapshot = ExtractSnapshot(events);

        Assert.Equal(ListingModes.All, snapshot.Mode);
        Assert.Equal(ListingModes.All, snapshot.Filters.Mode);
        Assert.Contains(snapshot.Listings, p => p.Mode == ListingModes.Rent);
        Assert.Contains(snapshot.Listings, p => p.Mode == ListingModes.Buy);
    }

    [Fact]
    public async Task PostAgUiExcludesRejectedPropertiesAcrossStateAndSearch()
    {
        var state = new AgUiSharedStateItem(
            Mode: ListingModes.Rent,
            Filters: new PropertyFilterQuery(Mode: ListingModes.Rent, NeighborhoodId: "gheorgheni"),
            Listings: [],
            FavoriteIds: ["prop-cj-01"],
            RejectedIds: ["prop-cj-01"],
            SelectedPropertyId: "prop-cj-01",
            ComparisonIds: [],
            ActiveView: "grid",
            ScheduledViewings: [],
            QuickChips: [],
            ActiveAnalysis: null,
            ActiveComparison: null,
            HighlightedRedFlagPropertyId: null,
            PendingViewingDraft: null);

        var input = new AgUiRunInputDto(
            ThreadId: "test-reject",
            RunId: "run-reject",
            State: JsonSerializer.SerializeToElement(state, _jsonOptions),
            Messages: [new AgUiMessageItem("msg-1", "user", JsonSerializer.SerializeToElement("Caută 2 camere mobilat modern în Gheorgheni"))],
            Tools: null,
            Context: null,
            ForwardedProps: null);

        HttpResponseMessage response = await _client.PostAsJsonAsync("/api/agent/ag-ui", input);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        List<AgUiStreamEvent> events = await ReadSseEventsAsync(response);
        AgUiSharedStateItem snapshot = ExtractSnapshot(events);

        Assert.DoesNotContain(snapshot.Listings, p => p.Id == "prop-cj-01");
        Assert.DoesNotContain("prop-cj-01", snapshot.FavoriteIds);
        Assert.Null(snapshot.SelectedPropertyId);
        Assert.Contains("prop-cj-01", snapshot.RejectedIds);
    }

    [Fact]
    public async Task PostAgUiReflectsManualFiltersAndProposesCompromiseWhenZeroOrOneResults()
    {
        var state = new AgUiSharedStateItem(
            Mode: ListingModes.Rent,
            Filters: new PropertyFilterQuery(
                Mode: ListingModes.Rent,
                MaxPrice: 550m,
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
            ThreadId: "test-compromise",
            RunId: "run-compromise",
            State: JsonSerializer.SerializeToElement(state, _jsonOptions),
            Messages: [new AgUiMessageItem("msg-1", "user", JsonSerializer.SerializeToElement("Ce opțiuni am pe filtrele selectate?"))],
            Tools: null,
            Context: null,
            ForwardedProps: null);

        HttpResponseMessage response = await _client.PostAsJsonAsync("/api/agent/ag-ui", input);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        List<AgUiStreamEvent> events = await ReadSseEventsAsync(response);
        AgUiSharedStateItem snapshot = ExtractSnapshot(events);
        string assistantReply = ExtractAssistantReply(events);

        Assert.True(snapshot.Listings.Count <= 1);
        Assert.Contains("550", assistantReply, StringComparison.Ordinal);
        Assert.Contains("Compromis", assistantReply, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(snapshot.QuickChips, chip => chip.Id.StartsWith("chip-compromise", StringComparison.Ordinal));
    }

    [Fact]
    public async Task PostAgUiSearchEmitsInlineRecommendationsAndValidStateDelta()
    {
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
            ThreadId: "test-be05-search",
            RunId: "run-be05-search",
            State: JsonSerializer.SerializeToElement(initialState, _jsonOptions),
            Messages: [new AgUiMessageItem("msg-1", "user", JsonSerializer.SerializeToElement("Vreau un apartament de 2 camere de închiriat în Gheorgheni, mobilat modern"))],
            Tools: null,
            Context: null,
            ForwardedProps: null);

        HttpResponseMessage response = await _client.PostAsJsonAsync("/api/agent/ag-ui", input);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        List<AgUiStreamEvent> events = await ReadSseEventsAsync(response);

        int deltaIndex = events.FindIndex(e => e.Type == "STATE_DELTA");
        int snapshotIndex = events.FindIndex(e => e.Type == "STATE_SNAPSHOT");
        int customIndex = events.FindIndex(e => e.Type == "CUSTOM");
        int textStartIndex = events.FindIndex(e => e.Type == "TEXT_MESSAGE_START");

        Assert.True(deltaIndex > 0);
        Assert.True(snapshotIndex > deltaIndex);
        Assert.True(customIndex > snapshotIndex);
        Assert.True(textStartIndex > customIndex);

        JsonElement deltaElement = Assert.IsType<JsonElement>(events[deltaIndex].Delta);
        Assert.Equal(JsonValueKind.Array, deltaElement.ValueKind);
        Assert.True(deltaElement.GetArrayLength() > 0);

        List<JsonElement> a2uiValues =
        [
            .. events
                .Where(e => e.Type == "CUSTOM" && e.Name == "a2ui")
                .Select(e => Assert.IsType<JsonElement>(e.Value)),
        ];

        JsonElement recommendations = Assert.Single(a2uiValues, v => v.GetProperty("type").GetString() == "RecommendedPropertiesCard");
        Assert.False(string.IsNullOrWhiteSpace(recommendations.GetProperty("heading").GetString()));
        JsonElement items = recommendations.GetProperty("items");
        Assert.InRange(items.GetArrayLength(), 1, 3);
        Assert.False(string.IsNullOrWhiteSpace(items[0].GetProperty("imageUrl").GetString()));
        JsonElement prefCard = Assert.Single(a2uiValues, v => v.GetProperty("type").GetString() == "PreferenceQuestionCard");
        Assert.True(prefCard.GetProperty("options").GetArrayLength() >= 2);
        Assert.Contains(a2uiValues, v => v.GetProperty("type").GetString() == "QuickChips");
    }

    [Fact]
    public async Task PostAgUiViewingRequestInterruptsThenPersistsConfirmedViewingOnApproval()
    {
        var initialState = new AgUiSharedStateItem(
            Mode: ListingModes.Rent,
            Filters: new PropertyFilterQuery(Mode: ListingModes.Rent),
            Listings: [],
            FavoriteIds: [],
            RejectedIds: [],
            SelectedPropertyId: "prop-cj-02",
            ComparisonIds: [],
            ActiveView: "detail",
            ScheduledViewings: [],
            QuickChips: [],
            ActiveAnalysis: null,
            ActiveComparison: null,
            HighlightedRedFlagPropertyId: null,
            PendingViewingDraft: null);

        var interruptInput = new AgUiRunInputDto(
            ThreadId: "test-be05-hitl",
            RunId: "run-be05-hitl-1",
            State: JsonSerializer.SerializeToElement(initialState, _jsonOptions),
            Messages: [new AgUiMessageItem("msg-1", "user", JsonSerializer.SerializeToElement("Programează o vizionare"))],
            Tools: null,
            Context: null,
            ForwardedProps: null);

        HttpResponseMessage response1 = await _client.PostAsJsonAsync("/api/agent/ag-ui", interruptInput);
        Assert.Equal(HttpStatusCode.OK, response1.StatusCode);

        List<AgUiStreamEvent> events1 = await ReadSseEventsAsync(response1);
        Assert.Contains(events1, e => e.Type == "INTERRUPT" && e.Reason == "human_approval");
        Assert.Contains(events1, e => e.Type == "RUN_FINISHED" && e.Outcome == "interrupt");

        AgUiSharedStateItem snapshot1 = ExtractSnapshot(events1);
        Assert.NotNull(snapshot1.PendingViewingDraft);
        Assert.Equal("prop-cj-02", snapshot1.PendingViewingDraft.PropertyId);

        List<ViewingRequestResponseDto>? viewingsBefore = await _client.GetFromJsonAsync<List<ViewingRequestResponseDto>>("/api/viewings");
        Assert.NotNull(viewingsBefore);
        Assert.DoesNotContain(viewingsBefore, v => v.PropertyId == "prop-cj-02");

        var confirmInput = new AgUiRunInputDto(
            ThreadId: "test-be05-hitl",
            RunId: "run-be05-hitl-2",
            State: JsonSerializer.SerializeToElement(snapshot1, _jsonOptions),
            Messages: [new AgUiMessageItem("tool-1", "tool", JsonSerializer.SerializeToElement(new { approved = true }, _jsonOptions), ToolCallId: "client-1")],
            Tools: null,
            Context: null,
            ForwardedProps: null);

        HttpResponseMessage response2 = await _client.PostAsJsonAsync("/api/agent/ag-ui", confirmInput);
        Assert.Equal(HttpStatusCode.OK, response2.StatusCode);

        List<AgUiStreamEvent> events2 = await ReadSseEventsAsync(response2);
        Assert.Contains(events2, e => e.Type == "RUN_FINISHED" && e.Outcome == "success");

        AgUiSharedStateItem snapshot2 = ExtractSnapshot(events2);
        Assert.Null(snapshot2.PendingViewingDraft);
        Assert.Contains(snapshot2.ScheduledViewings, v => v.PropertyId == "prop-cj-02" && v.Status == ViewingStatuses.Confirmed);

        List<ViewingRequestResponseDto>? viewingsAfter = await _client.GetFromJsonAsync<List<ViewingRequestResponseDto>>("/api/viewings");
        Assert.NotNull(viewingsAfter);
        Assert.Contains(viewingsAfter, v => v.PropertyId == "prop-cj-02" && v.Status == ViewingStatuses.Confirmed);
    }

    [Fact]
    public async Task PostAgUiBase64InspirationImageStreamsRecommendedCardsAndQuickChips()
    {
        string base64Image = "data:image/jpeg;base64," + Convert.ToBase64String([0xFF, 0xD8, 0xFF, 0xE0]);

        var input = new AgUiRunInputDto(
            ThreadId: "test-be06-vision",
            RunId: "run-be06-vision",
            State: null,
            Messages: [new AgUiMessageItem("msg-1", "user", JsonSerializer.SerializeToElement("Caută apartamente ca în poza atașată"))],
            Tools: null,
            Context: null,
            ForwardedProps: JsonSerializer.SerializeToElement(new
            {
                inspirationImage = base64Image,
                inspirationVibeHints = _visionHints,
            }, _jsonOptions));

        HttpResponseMessage response = await _client.PostAsJsonAsync("/api/agent/ag-ui", input);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        List<AgUiStreamEvent> events = await ReadSseEventsAsync(response);
        Assert.Contains(events, e => e.Type == "RUN_FINISHED" && e.Outcome == "success");
        Assert.Contains(events, e => e.Type == "TOOL_CALL_START" && e.ToolCallName == CozyNestToolNames.FrontendUpdateFilters);

        List<JsonElement> a2uiValues =
        [
            .. events
                .Where(e => e.Type == "CUSTOM" && e.Name == "a2ui")
                .Select(e => Assert.IsType<JsonElement>(e.Value)),
        ];

        JsonElement recommendations = Assert.Single(a2uiValues, v => v.GetProperty("type").GetString() == "RecommendedPropertiesCard");
        Assert.InRange(recommendations.GetProperty("items").GetArrayLength(), 1, 3);
        Assert.Contains(a2uiValues, v => v.GetProperty("type").GetString() == "QuickChips");

        string reply = ExtractAssistantReply(events);
        Assert.True(reply.Length is > 0 and < 180);
    }

    [Fact]
    public async Task PostAgUiMalformedInspirationImageFallsBackGracefullyWithoutStreamErrors()
    {
        var input = new AgUiRunInputDto(
            ThreadId: "test-be06-bad-img",
            RunId: "run-be06-bad-img",
            State: null,
            Messages: [new AgUiMessageItem("msg-1", "user", JsonSerializer.SerializeToElement("Poză de inspirație"))],
            Tools: null,
            Context: null,
            ForwardedProps: JsonSerializer.SerializeToElement(new
            {
                inspirationImage = "data:image/jpeg;base64,!!!not-valid-base64!!!",
            }, _jsonOptions));

        HttpResponseMessage response = await _client.PostAsJsonAsync("/api/agent/ag-ui", input);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        List<AgUiStreamEvent> events = await ReadSseEventsAsync(response);
        Assert.Contains(events, e => e.Type == "RUN_FINISHED" && e.Outcome == "success");
        Assert.DoesNotContain(events, e => e.Type == "RUN_ERROR");
    }

    private static string ExtractAssistantReply(IReadOnlyList<AgUiStreamEvent> events) =>
        string.Concat(events
            .Where(e => e.Type == "TEXT_MESSAGE_CONTENT")
            .Select(e => e.Delta is JsonElement el && el.ValueKind == JsonValueKind.String
                ? el.GetString()
                : e.Delta?.ToString()));

    private static async Task<List<AgUiStreamEvent>> ReadSseEventsAsync(HttpResponseMessage response)
    {
        string body = await response.Content.ReadAsStringAsync();
        List<AgUiStreamEvent> events = [];

        foreach (string line in body.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!line.StartsWith("data:", StringComparison.Ordinal))
            {
                continue;
            }

            string json = line["data:".Length..].Trim();
            AgUiStreamEvent? parsed = JsonSerializer.Deserialize<AgUiStreamEvent>(json, _jsonOptions);

            if (parsed is not null)
            {
                events.Add(parsed);
            }
        }

        return events;
    }

    private static AgUiSharedStateItem ExtractSnapshot(IReadOnlyList<AgUiStreamEvent> events)
    {
        AgUiStreamEvent snapshotEvent = Assert.Single(events, e => e.Type == "STATE_SNAPSHOT");
        Assert.NotNull(snapshotEvent.Snapshot);
        JsonElement snapshotElement = Assert.IsType<JsonElement>(snapshotEvent.Snapshot);
        AgUiSharedStateItem? snapshot = snapshotElement.Deserialize<AgUiSharedStateItem>(_jsonOptions);
        Assert.NotNull(snapshot);

        return snapshot;
    }
}
