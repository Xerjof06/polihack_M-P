namespace CozyNest.Application.Agent;

public sealed record ViewingBookingDraftItem(
    string PropertyId,
    string PropertyTitle,
    decimal ListingPrice,
    decimal? SuggestedPrice,
    DateTimeOffset ProposedDateTime,
    string MessageToOwner);
