namespace Bmw.Application.Diagnostics;

public sealed record AiAnalysisResponseDto(
    bool IsFallback,
    string Summary,
    string RiskOrEfficiencyLevel,
    IReadOnlyList<AiActionItem> RecommendedActions,
    IReadOnlyList<MapPointItem> MapPoints,
    IReadOnlyList<McpToolCallItem> McpToolsExecuted,
    DealerTicketItem? GeneratedTicket);
