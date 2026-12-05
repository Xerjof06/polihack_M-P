namespace CozyNest.Application.RealEstate;

public sealed record PropertyAnalysisResponseDto(
    PropertyResponseDto Property,
    NeighborhoodResponseDto Neighborhood,
    FairPriceAnalysisDto FairPrice,
    TrueCostBreakdownDto TrueCost);
