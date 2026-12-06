namespace CozyNest.Application.Leads;

public sealed record PreQualifiedLeadResponseDto(
    string Id,
    string PropertyId,
    string PropertyTitle,
    string PropertyNeighborhood,
    string PropertyMode,
    decimal PropertyPrice,
    string ClientName,
    string? ClientPhone,
    string? ClientEmail,
    string? PreferredMoveIn,
    string? ClientNote,
    decimal? BudgetMaxEur,
    int? DesiredRooms,
    IReadOnlyList<string> KeyPreferences,
    string ReadinessLabel,
    int MatchScore,
    string AiSummary,
    IReadOnlyList<LeadChatMessageDto> ChatTranscript,
    string Status,
    DateTimeOffset CreatedAtUtc);
