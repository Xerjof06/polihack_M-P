namespace CozyNest.Application.Leads;

public sealed record LeadQualificationResult(
    decimal? BudgetMaxEur,
    int? DesiredRooms,
    string? MoveInTimeline,
    IReadOnlyList<string> KeyPreferences,
    string ReadinessLabel,
    int MatchScore,
    string Summary);
