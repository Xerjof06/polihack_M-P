using System.Text.Json;
using System.Text.RegularExpressions;

using CozyNest.Api.Tests.Infrastructure;
using CozyNest.Application.Agent;
using CozyNest.Application.RealEstate;
using CozyNest.Domain.RealEstate;

namespace CozyNest.Api.Tests.Agent;

public sealed partial class AgUiProtocolAndContractTests : IClassFixture<ApiTestFactory>
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    private readonly AgUiSseTestClient _sseClient;

    public AgUiProtocolAndContractTests(ApiTestFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _sseClient = new AgUiSseTestClient(factory.CreateClient());
    }

    [Fact]
    public async Task StateSnapshotMatchesCanonicalSharedContractShapeExactly()
    {
        AgUiSseRunTrace trace = await _sseClient.RunAsync(new AgUiRunInputDto(
            ThreadId: "proto-contract",
            RunId: "run-proto-contract",
            State: null,
            Messages: [new AgUiMessageItem("m1", "user", JsonSerializer.SerializeToElement("Caută chirie cozy în Gheorgheni"))],
            Tools: null,
            Context: null,
            ForwardedProps: null));

        trace.AssertProtocolIntegrity();
        trace.ValidateA2UiPayloads();

        string contractsPath = Path.Combine(
            ApiTestHost.FindRepositoryRoot(),
            "shared",
            "contracts",
            "cozynest-contracts.ts");
        string contractsSource = await File.ReadAllTextAsync(contractsPath);

        HashSet<string> canonicalKeys = ExtractInterfaceFields(contractsSource, "CozyNestSharedState");
        Assert.NotEmpty(canonicalKeys);

        JsonElement rawSnapshot = trace.ExtractRawSnapshotElement();
        Assert.Equal(JsonValueKind.Object, rawSnapshot.ValueKind);

        HashSet<string> emittedKeys =
        [
            .. rawSnapshot.EnumerateObject().Select(p => p.Name),
        ];

        foreach (string expectedKey in canonicalKeys)
        {
            Assert.Contains(expectedKey, emittedKeys);
        }
    }

    [Fact]
    public async Task TrailingFrontendToolResultTerminatesCleanlyWithoutLooping()
    {
        AgUiSseRunTrace trace = await _sseClient.RunAsync(new AgUiRunInputDto(
            ThreadId: "proto-tool-ack",
            RunId: "run-proto-tool-ack",
            State: null,
            Messages:
            [
                new AgUiMessageItem("m1", "user", JsonSerializer.SerializeToElement("Caut apartament în Zorilor")),
                new AgUiMessageItem("t1", "tool", JsonSerializer.SerializeToElement(new { updated = true }, _jsonOptions), ToolCallId: "client-1"),
            ],
            Tools: null,
            Context: null,
            ForwardedProps: null));

        trace.AssertProtocolIntegrity();
        Assert.DoesNotContain(trace.Events, e => e.Type == "TEXT_MESSAGE_START");
        Assert.DoesNotContain(trace.Events, e => e.Type == "TOOL_CALL_START");
        Assert.Equal("success", trace.Events[^1].Outcome?.Type);
    }

    [Fact]
    public async Task AllCoreA2UiCardTypesPassStrictSchemaValidation()
    {
        // 1. Search -> QuickChips + RecommendedPropertiesCard + PreferenceQuestionCard
        AgUiSseRunTrace searchTrace = await _sseClient.RunAsync(new AgUiRunInputDto(
            ThreadId: "proto-cards-1",
            RunId: "run-proto-cards-1",
            State: null,
            Messages: [new AgUiMessageItem("m1", "user", JsonSerializer.SerializeToElement("Caut chirie 2 camere în Gheorgheni"))],
            Tools: null,
            Context: null,
            ForwardedProps: null));
        searchTrace.AssertProtocolIntegrity();
        searchTrace.ValidateA2UiPayloads();

        // 2. Analysis -> FairPriceCard + TrueCostCard + QuickChips
        AgUiSharedStateItem analysisState = searchTrace.ExtractSnapshot() with { SelectedPropertyId = "prop-cj-03" };
        AgUiSseRunTrace analysisTrace = await _sseClient.RunAsync(new AgUiRunInputDto(
            ThreadId: "proto-cards-2",
            RunId: "run-proto-cards-2",
            State: JsonSerializer.SerializeToElement(analysisState, _jsonOptions),
            Messages: [new AgUiMessageItem("m2", "user", JsonSerializer.SerializeToElement("Analizează prețul și costurile de iarnă"))],
            Tools: null,
            Context: null,
            ForwardedProps: null));
        analysisTrace.AssertProtocolIntegrity();
        analysisTrace.ValidateA2UiPayloads();
        Assert.Contains(analysisTrace.ExtractA2UiPayloads(), p => p.GetProperty("type").GetString() == "FairPriceCard");
        Assert.Contains(analysisTrace.ExtractA2UiPayloads(), p => p.GetProperty("type").GetString() == "TrueCostCard");

        // 3. Compare -> PropertyComparator + QuickChips
        AgUiSharedStateItem compareState = analysisState with { FavoriteIds = ["prop-cj-01", "prop-cj-02"] };
        AgUiSseRunTrace compareTrace = await _sseClient.RunAsync(new AgUiRunInputDto(
            ThreadId: "proto-cards-3",
            RunId: "run-proto-cards-3",
            State: JsonSerializer.SerializeToElement(compareState, _jsonOptions),
            Messages: [new AgUiMessageItem("m3", "user", JsonSerializer.SerializeToElement("Compară favoritele"))],
            Tools: null,
            Context: null,
            ForwardedProps: null));
        compareTrace.AssertProtocolIntegrity();
        compareTrace.ValidateA2UiPayloads();
        Assert.Contains(compareTrace.ExtractA2UiPayloads(), p => p.GetProperty("type").GetString() == "PropertyComparator");
    }

    private static HashSet<string> ExtractInterfaceFields(string tsSource, string interfaceName)
    {
        Match blockMatch = Regex.Match(
            tsSource,
            $@"export interface {interfaceName}\s*\{{(?<body>[^}}]+)\}}",
            RegexOptions.Singleline | RegexOptions.CultureInvariant);
        Assert.True(blockMatch.Success, $"Interface '{interfaceName}' was not found in shared contracts.");

        HashSet<string> fields = new(StringComparer.Ordinal);

        foreach (Match fieldMatch in InterfaceFieldRegex().Matches(blockMatch.Groups["body"].Value))
        {
            fields.Add(fieldMatch.Groups[1].Value);
        }

        return fields;
    }

    [GeneratedRegex(@"readonly\s+([a-zA-Z0-9_]+)\s*:", RegexOptions.CultureInvariant)]
    private static partial Regex InterfaceFieldRegex();
}

