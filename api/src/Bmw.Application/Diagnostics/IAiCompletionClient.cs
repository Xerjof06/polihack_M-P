namespace Bmw.Application.Diagnostics;

public interface IAiCompletionClient
{
    Task<AiAnalysisResponseDto?> CompleteWithMcpToolsAsync(
        AiAnalysisRequestDto request,
        IBmwMcpToolbox toolbox,
        CancellationToken cancellationToken = default);
}
