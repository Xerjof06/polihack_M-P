using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using CozyNest.Application.Agent;

namespace CozyNest.Api.Tests.Agent;

internal sealed class AgUiSseTestClient(HttpClient client)
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly string[] _validOutcomes = ["success", "cancelled"];

    public async Task<AgUiSseRunTrace> RunAsync(AgUiRunInputDto input, CancellationToken cancellationToken = default)
    {
        HttpResponseMessage response = await client.PostAsJsonAsync("/api/agent/ag-ui", input, _jsonOptions, cancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);

        string rawBody = await response.Content.ReadAsStringAsync(cancellationToken);
        List<AgUiStreamEvent> events = [];
        List<JsonElement> rawFrames = [];

        foreach (string line in rawBody.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!line.StartsWith("data:", StringComparison.Ordinal))
            {
                continue;
            }

            string json = line["data:".Length..].Trim();
            using JsonDocument doc = JsonDocument.Parse(json);
            rawFrames.Add(doc.RootElement.Clone());

            AgUiStreamEvent? parsed = doc.RootElement.Deserialize<AgUiStreamEvent>(_jsonOptions);
            Assert.NotNull(parsed);
            events.Add(parsed);
        }

        Assert.NotEmpty(events);

        return new AgUiSseRunTrace(events, rawFrames);
    }
}

internal sealed class AgUiSseRunTrace(IReadOnlyList<AgUiStreamEvent> events, IReadOnlyList<JsonElement> rawFrames)
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly string[] _validOutcomes = ["success", "cancelled"];

    public IReadOnlyList<AgUiStreamEvent> Events { get; } = events;

    public IReadOnlyList<JsonElement> RawFrames { get; } = rawFrames;

    public void AssertProtocolIntegrity()
    {
        Assert.NotEmpty(Events);
        Assert.Equal("RUN_STARTED", Events[0].Type);
        Assert.Equal("RUN_FINISHED", Events[^1].Type);
        Assert.DoesNotContain(Events, e => e.Type == "RUN_ERROR");

        // Every STEP_STARTED has a matching STEP_FINISHED.
        var activeSteps = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (AgUiStreamEvent ev in Events)
        {
            if (ev.Type == "STEP_STARTED")
            {
                Assert.False(string.IsNullOrWhiteSpace(ev.StepName));
                activeSteps[ev.StepName!] = activeSteps.GetValueOrDefault(ev.StepName!) + 1;
            }
            else if (ev.Type == "STEP_FINISHED")
            {
                Assert.False(string.IsNullOrWhiteSpace(ev.StepName));
                int current = activeSteps.GetValueOrDefault(ev.StepName!);
                Assert.True(current > 0, $"STEP_FINISHED '{ev.StepName}' had no matching STEP_STARTED.");
                activeSteps[ev.StepName!] = current - 1;
            }
        }

        Assert.All(activeSteps, pair => Assert.Equal(0, pair.Value));

        // Every TOOL_CALL_START has matching TOOL_CALL_ARGS and TOOL_CALL_END with identical toolCallId.
        var toolStarts = Events.Where(e => e.Type == "TOOL_CALL_START").ToList();

        foreach (AgUiStreamEvent start in toolStarts)
        {
            Assert.False(string.IsNullOrWhiteSpace(start.ToolCallId));
            Assert.False(string.IsNullOrWhiteSpace(start.ToolCallName));
            Assert.Contains(Events, e => e.Type == "TOOL_CALL_ARGS" && e.ToolCallId == start.ToolCallId);
            Assert.Contains(Events, e => e.Type == "TOOL_CALL_END" && e.ToolCallId == start.ToolCallId);
        }

        // Every TEXT_MESSAGE_START has a matching TEXT_MESSAGE_END with identical messageId.
        foreach (AgUiStreamEvent msgStart in Events.Where(e => e.Type == "TEXT_MESSAGE_START"))
        {
            Assert.False(string.IsNullOrWhiteSpace(msgStart.MessageId));
            Assert.Contains(Events, e => e.Type == "TEXT_MESSAGE_END" && e.MessageId == msgStart.MessageId);
        }

        // RUN_FINISHED outcome must be an object with type in {success, interrupt, cancelled} (AG-UI 1.0 schema).
        AgUiStreamEvent finished = Events[^1];
        Assert.NotNull(finished.Outcome);
        Assert.Contains(finished.Outcome!.Type, _validOutcomes);
    }

    public AgUiSharedStateItem ExtractSnapshot()
    {
        AgUiStreamEvent snapshotEvent = Assert.Single(Events, e => e.Type == "STATE_SNAPSHOT");
        Assert.NotNull(snapshotEvent.Snapshot);
        JsonElement snapshotElement = Assert.IsType<JsonElement>(snapshotEvent.Snapshot);
        AgUiSharedStateItem? snapshot = snapshotElement.Deserialize<AgUiSharedStateItem>(_jsonOptions);
        Assert.NotNull(snapshot);

        return snapshot;
    }

    public JsonElement ExtractRawSnapshotElement()
    {
        JsonElement frame = Assert.Single(RawFrames, f => f.GetProperty("type").GetString() == "STATE_SNAPSHOT");

        return frame.GetProperty("snapshot");
    }

    public IReadOnlyList<JsonElement> ExtractA2UiPayloads() =>
        [
            .. Events
                .Where(e => e.Type == "CUSTOM" && e.Name == "a2ui")
                .Select(e => Assert.IsType<JsonElement>(e.Value)),
        ];

    public string ExtractAssistantReply() =>
        string.Concat(Events
            .Where(e => e.Type == "TEXT_MESSAGE_CONTENT")
            .Select(e => e.Delta is JsonElement el && el.ValueKind == JsonValueKind.String
                ? el.GetString()
                : e.Delta?.ToString()));

    public IReadOnlyList<string> ExtractToolCallNames() =>
        [
            .. Events
                .Where(e => e.Type == "TOOL_CALL_START" && !string.IsNullOrWhiteSpace(e.ToolCallName))
                .Select(e => e.ToolCallName!),
        ];

    public void ValidateA2UiPayloads()
    {
        foreach (JsonElement payload in ExtractA2UiPayloads())
        {
            string? type = payload.GetProperty("type").GetString();
            Assert.False(string.IsNullOrWhiteSpace(type));

            switch (type)
            {
                case "QuickChips":
                    JsonElement chips = payload.GetProperty("chips");
                    Assert.Equal(JsonValueKind.Array, chips.ValueKind);
                    Assert.True(chips.GetArrayLength() > 0);
                    foreach (JsonElement chip in chips.EnumerateArray())
                    {
                        Assert.False(string.IsNullOrWhiteSpace(chip.GetProperty("id").GetString()));
                        Assert.False(string.IsNullOrWhiteSpace(chip.GetProperty("label").GetString()));
                        Assert.False(string.IsNullOrWhiteSpace(chip.GetProperty("prompt").GetString()));
                    }

                    break;

                case "FairPriceCard":
                    JsonElement analysis = payload.GetProperty("analysis");
                    Assert.False(string.IsNullOrWhiteSpace(analysis.GetProperty("propertyId").GetString()));
                    Assert.False(string.IsNullOrWhiteSpace(analysis.GetProperty("verdict").GetString()));
                    Assert.False(string.IsNullOrWhiteSpace(analysis.GetProperty("negotiationArgument").GetString()));
                    Assert.True(analysis.GetProperty("expectedFairPrice").GetDecimal() > 0m);
                    break;

                case "TrueCostCard":
                    JsonElement breakdown = payload.GetProperty("breakdown");
                    Assert.False(string.IsNullOrWhiteSpace(breakdown.GetProperty("propertyId").GetString()));
                    Assert.False(string.IsNullOrWhiteSpace(breakdown.GetProperty("mode").GetString()));
                    Assert.False(string.IsNullOrWhiteSpace(breakdown.GetProperty("upcomingProjectsSummary").GetString()));
                    break;

                case "PropertyComparator":
                    JsonElement comparison = payload.GetProperty("comparison");
                    Assert.True(comparison.GetProperty("items").GetArrayLength() >= 2);
                    Assert.False(string.IsNullOrWhiteSpace(comparison.GetProperty("bestValuePropertyId").GetString()));
                    Assert.False(string.IsNullOrWhiteSpace(comparison.GetProperty("lowestTrueCostPropertyId").GetString()));
                    Assert.False(string.IsNullOrWhiteSpace(comparison.GetProperty("coziestPropertyId").GetString()));
                    Assert.False(string.IsNullOrWhiteSpace(comparison.GetProperty("summary").GetString()));
                    break;

                case "RecommendedPropertiesCard":
                    Assert.False(string.IsNullOrWhiteSpace(payload.GetProperty("heading").GetString()));
                    Assert.True(payload.GetProperty("items").GetArrayLength() > 0);
                    break;

                case "PreferenceQuestionCard":
                    Assert.False(string.IsNullOrWhiteSpace(payload.GetProperty("questionId").GetString()));
                    Assert.False(string.IsNullOrWhiteSpace(payload.GetProperty("question").GetString()));
                    Assert.True(payload.GetProperty("options").GetArrayLength() >= 2);
                    break;
            }
        }
    }
}
