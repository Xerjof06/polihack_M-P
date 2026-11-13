namespace Api.Models;

/// <summary>
/// Cererea trimisa din Angular catre Backend pentru analiza AI.
/// Modificati proprietatile in primele 60 de minute dupa anuntarea temei.
/// </summary>
public record AiAnalysisRequest(
    string ScenarioName,
    string UserInput,
    Dictionary<string, object>? TelemetryContext
);

/// <summary>
/// Raspunsul structurat intors catre Angular.
/// </summary>
public record AiAnalysisResponse(
    bool IsFallback,
    string Summary,
    string RiskOrEfficiencyLevel,
    List<AiActionItem> RecommendedActions,
    List<MapPointDto> MapPoints
);

public record AiActionItem(
    string Title,
    string Description,
    string Priority
);

public record MapPointDto(
    string Label,
    double Lat,
    double Lng,
    string Category
);
