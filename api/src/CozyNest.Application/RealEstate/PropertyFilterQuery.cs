namespace CozyNest.Application.RealEstate;

public sealed record PropertyFilterQuery(
    string? Mode = null,
    decimal? MaxPrice = null,
    int? MinSqm = null,
    int? Rooms = null,
    string? NeighborhoodId = null,
    IReadOnlyList<string>? VibeTags = null,
    bool PetFriendly = false,
    bool CentralHeatingOnly = false,
    bool WorkFromHomeReady = false,
    IReadOnlyList<string>? ExcludeIds = null,
    string? SearchQuery = null);
