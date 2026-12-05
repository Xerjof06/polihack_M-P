namespace CozyNest.Application.RealEstate;

public sealed record NeighborhoodResponseDto(
    string Id,
    string Name,
    string City,
    decimal AvgRentPerSqm,
    decimal AvgBuyPerSqm,
    int DevelopmentPotentialScore,
    int QuietnessScore,
    int TransitScore,
    IReadOnlyList<string> UpcomingProjects);
