using System.Text.Json;

using CozyNest.Application.Agent;
using CozyNest.Application.RealEstate;
using CozyNest.Domain.RealEstate;

using Microsoft.Extensions.Logging.Abstractions;

namespace CozyNest.Application.Tests.Agent;

public sealed class CozyNestAgentOrchestratorTests
{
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
        private static readonly PropertyResponseDto _sample = new(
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
            ["cozy", "scandinavian"],
            ["https://example.com/1.jpg"],
            "Luminos",
            [],
            "Andreea",
            96,
            FairPriceVerdicts.GreatDeal,
            -8.5m);

        public Task<IReadOnlyList<PropertyResponseDto>> SearchProperties(
            PropertyFilterQuery query,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PropertyResponseDto>>([_sample]);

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
