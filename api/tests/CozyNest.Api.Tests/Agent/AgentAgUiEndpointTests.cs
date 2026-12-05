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
        string assistantReply = string.Concat(events.Where(e => e.Type == "TEXT_MESSAGE_CONTENT").Select(e => e.Delta));

        Assert.True(snapshot.Listings.Count <= 1);
        Assert.Contains("550", assistantReply, StringComparison.Ordinal);
        Assert.Contains("Compromis", assistantReply, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(snapshot.QuickChips, chip => chip.Id.StartsWith("chip-compromise", StringComparison.Ordinal));
    }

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
