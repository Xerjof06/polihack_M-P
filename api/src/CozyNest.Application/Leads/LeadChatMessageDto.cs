namespace CozyNest.Application.Leads;

public sealed record LeadChatMessageDto(
    string Role,
    string Content,
    DateTimeOffset? Timestamp = null);
