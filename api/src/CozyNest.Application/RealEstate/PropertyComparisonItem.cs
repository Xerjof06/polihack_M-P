namespace CozyNest.Application.RealEstate;

public sealed record PropertyComparisonItem(
    PropertyResponseDto Property,
    NeighborhoodResponseDto Neighborhood,
    FairPriceAnalysisDto FairPrice,
    TrueCostBreakdownDto TrueCost);
