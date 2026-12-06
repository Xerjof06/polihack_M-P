namespace CozyNest.Domain.Leads;

public sealed record LeadChatMessage(
    string Role,
    string Content,
    DateTimeOffset? Timestamp = null);
