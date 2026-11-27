using Bmw.Application.Errors;

namespace Bmw.Application.Diagnostics;

public interface IDiagnosticsService
{
    Task<Outcome<AiAnalysisResponseDto>> AnalyzeScenario(
        AiAnalysisRequestDto request,
        CancellationToken cancellationToken = default);

    IReadOnlyList<VehicleProfileResponseDto> GetVehicles();

    IReadOnlyList<KnowledgeArticleResponseDto> GetKnowledgeBase();
}
