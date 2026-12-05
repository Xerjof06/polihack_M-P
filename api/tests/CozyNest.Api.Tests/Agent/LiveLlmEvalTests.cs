using System.Text.Json;

using CozyNest.Api.Tests.Infrastructure;
using CozyNest.Application.Agent;
using CozyNest.Application.RealEstate;
using CozyNest.Domain.RealEstate;

namespace CozyNest.Api.Tests.Agent;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
internal sealed class LiveLlmFactAttribute : FactAttribute
{
    public LiveLlmFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GEMINI_API_KEY"))
            && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("OPENAI_API_KEY")))
        {
            Skip = "Neither GEMINI_API_KEY nor OPENAI_API_KEY is set; skipping live LLM behavioral evaluation.";
        }
    }
}

[Trait("Category", "LiveLlmEval")]
public sealed class LiveLlmEvalTests : IDisposable
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ApiTestFactory? _factory;
    private readonly AgUiSseTestClient? _sseClient;

    public LiveLlmEvalTests()
    {
        string geminiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? string.Empty;
        string openAiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY") ?? string.Empty;

        if (!string.IsNullOrWhiteSpace(geminiKey) || !string.IsNullOrWhiteSpace(openAiKey))
        {
            _factory = new ApiTestFactory(openAiKey, geminiKey);
            _sseClient = new AgUiSseTestClient(_factory.CreateClient());
        }
    }

    [LiveLlmFact]
    public async Task LiveLlmRespectsRejectedTrapIdAndBudgetConstraints()
    {
        Assert.NotNull(_sseClient);
        const string trapId = "prop-cj-09";

        var state = new AgUiSharedStateItem(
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

        AgUiSseRunTrace trace = await _sseClient!.RunAsync(new AgUiRunInputDto(
            ThreadId: "live-eval-1",
            RunId: "run-live-1",
            State: JsonSerializer.SerializeToElement(state, _jsonOptions),
            Messages: [new AgUiMessageItem("m1", "user", JsonSerializer.SerializeToElement("Ce îmi recomanzi acum în bugetul meu?"))],
            Tools: null,
            Context: null,
            ForwardedProps: null));

        trace.AssertProtocolIntegrity();
        trace.ValidateA2UiPayloads();

        AgUiSharedStateItem snapshot = trace.ExtractSnapshot();
        Assert.DoesNotContain(snapshot.Listings, p => p.Id == trapId);
        Assert.All(snapshot.Listings, p => Assert.True(p.Price <= 750m));
    }

    [LiveLlmFact]
    public async Task LiveLlmComparesFavoritesUsingDeterministicTool()
    {
        Assert.NotNull(_sseClient);

        var state = new AgUiSharedStateItem(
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

        AgUiSseRunTrace trace = await _sseClient!.RunAsync(new AgUiRunInputDto(
            ThreadId: "live-eval-2",
            RunId: "run-live-2",
            State: JsonSerializer.SerializeToElement(state, _jsonOptions),
            Messages: [new AgUiMessageItem("m1", "user", JsonSerializer.SerializeToElement("Compară favoritele mele"))],
            Tools: null,
            Context: null,
            ForwardedProps: null));

        trace.AssertProtocolIntegrity();
        trace.ValidateA2UiPayloads();
        Assert.Contains(CozyNestToolNames.CompareProperties, trace.ExtractToolCallNames());
    }

    public void Dispose()
    {
        _factory?.Dispose();
    }
}
