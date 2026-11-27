using Bmw.Application.Diagnostics;
using Bmw.Application.Errors;
using Bmw.Application.Health;
using Bmw.Domain.Diagnostics;

using Microsoft.Extensions.DependencyInjection;

namespace Bmw.Application.Tests.Diagnostics;

public sealed class DiagnosticsServiceTests
{
    [Fact]
    public async Task AnalyzeScenarioReturnsRefusalWhenExplicitVehicleIsUnknown()
    {
        using ServiceProvider provider = BuildProvider(llmResult: null);
        IDiagnosticsService service = provider.GetRequiredService<IDiagnosticsService>();

        Outcome<AiAnalysisResponseDto> outcome = await service.AnalyzeScenario(
            new AiAnalysisRequestDto
            {
                VehicleId = "missing-vehicle",
                SymptomInput = "Nu merge Remote 3D View",
                ScenarioName = "Test",
            });

        Assert.NotNull(outcome.Refusal);
        Assert.Equal(ErrorCode.VehicleNotFound, outcome.Refusal.Code);
        Assert.Single(outcome.Refusal.Fields);
    }

    [Fact]
    public async Task AnalyzeScenarioExecutesAllFourMcpToolsInFallback()
    {
        using ServiceProvider provider = BuildProvider(llmResult: null);
        IDiagnosticsService service = provider.GetRequiredService<IDiagnosticsService>();

        Outcome<AiAnalysisResponseDto> outcome = await service.AnalyzeScenario(
            new AiAnalysisRequestDto
            {
                VehicleId = null,
                SymptomInput = "X5 import SUA nu are semnal",
                ScenarioName = "US Import",
            });

        Assert.Null(outcome.Refusal);
        Assert.True(outcome.Value.IsFallback);
        Assert.Equal(4, outcome.Value.McpToolsExecuted.Count);
        Assert.Equal(DiagnosticRiskLevel.Critical, outcome.Value.RiskOrEfficiencyLevel);
        Assert.NotNull(outcome.Value.GeneratedTicket);
    }

    private static ServiceProvider BuildProvider(AiAnalysisResponseDto? llmResult)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication();
        services.AddSingleton<ICarDataDatasetProvider, FakeVehicles>();
        services.AddSingleton<IKnowledgeBaseProvider, FakeKnowledge>();
        services.AddSingleton<IDatasetHealthProbe, FakeProbe>();
        services.AddSingleton<IAiCompletionClient>(new StubAiClient(llmResult));

        return services.BuildServiceProvider();
    }

    private sealed class StubAiClient(AiAnalysisResponseDto? response) : IAiCompletionClient
    {
        public Task<AiAnalysisResponseDto?> CompleteWithMcpToolsAsync(
            AiAnalysisRequestDto request,
            IBmwMcpToolbox toolbox,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(response);
    }

    private sealed class FakeProbe : IDatasetHealthProbe
    {
        public Task<bool> CanReadDatasetsAsync(CancellationToken cancellationToken = default) => Task.FromResult(true);
    }

    private sealed class FakeVehicles : ICarDataDatasetProvider
    {
        public IReadOnlyList<CarDataVehicleProfile> GetVehicles() =>
        [
            new CarDataVehicleProfile(
                "bmw-x5-g05-us",
                "5UXCR6C08R9U40112",
                "BMW X5 G05 Import SUA (2024)",
                "OS 8.5",
                "RO",
                "US",
                420,
                true,
                3,
                50,
                "AT&T US Telematics",
                false,
                "6.5",
                null,
                44.4268,
                26.1025,
                "București, RO"),
        ];
    }

    private sealed class FakeKnowledge : IKnowledgeBaseProvider
    {
        public IReadOnlyList<KnowledgeBaseArticle> GetArticles() =>
        [
            new KnowledgeBaseArticle(
                "KB-US-IMPORT-ROAMING",
                "US eSIM roaming blocked",
                "TSB-CD-ROAMING-EU-US",
                ["OS 8.5"],
                ["RO"],
                ["sua", "us", "import"],
                "REGIONAL_ESIM_ROAMING_RESTRICTION",
                "US eSIM lacks EU roaming",
                ["Use CarPlay / Android Auto"],
                true),
        ];
    }
}
