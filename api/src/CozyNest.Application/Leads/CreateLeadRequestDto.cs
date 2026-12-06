using CozyNest.Application.RealEstate;

namespace CozyNest.Application.Leads;

public sealed record CreateLeadRequestDto
{
    public string PropertyId { get; init; } = string.Empty;

    public string ClientName { get; init; } = string.Empty;

    public string? ClientPhone { get; init; }

    public string? ClientEmail { get; init; }

    public string? PreferredMoveIn { get; init; }

    public string? ClientNote { get; init; }

    public bool ConsentToShareChat { get; init; }

    public PropertyFilterQuery? ActiveFilters { get; init; }

    public IReadOnlyList<LeadChatMessageDto> ChatTranscript { get; init; } = [];
}
