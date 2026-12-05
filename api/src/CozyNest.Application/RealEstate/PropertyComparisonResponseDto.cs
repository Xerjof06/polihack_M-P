namespace CozyNest.Application.RealEstate;

public sealed record PropertyComparisonResponseDto(
    IReadOnlyList<PropertyComparisonItem> Items,
    string BestValuePropertyId,
    string LowestTrueCostPropertyId,
    string CoziestPropertyId,
    string Summary);
