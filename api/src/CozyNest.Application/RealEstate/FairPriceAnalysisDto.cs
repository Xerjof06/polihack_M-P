namespace CozyNest.Application.RealEstate;

public sealed record FairPriceAnalysisDto(
    string PropertyId,
    decimal ListingPrice,
    decimal PricePerSqm,
    decimal NeighborhoodMedianPerSqm,
    decimal ExpectedFairPrice,
    string Verdict,
    decimal DeltaPercent,
    decimal SuggestedNegotiationTarget,
    string NegotiationArgument,
    IReadOnlyList<string> ReasoningFactors);
