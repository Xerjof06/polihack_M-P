using Api.Models;

namespace Api.Services;

public interface IAiService
{
    Task<AiAnalysisResponse> AnalyzeScenarioAsync(AiAnalysisRequest request, CancellationToken ct = default);
}
