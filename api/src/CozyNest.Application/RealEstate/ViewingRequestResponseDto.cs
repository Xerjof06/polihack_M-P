namespace CozyNest.Application.RealEstate;

public sealed record ViewingRequestResponseDto(
    Guid Id,
    string PropertyId,
    string PropertyTitle,
    string UserId,
    DateTimeOffset ProposedDateTime,
    decimal? ProposedPrice,
    string MessageToOwner,
    string Status,
    DateTimeOffset CreatedAt);
