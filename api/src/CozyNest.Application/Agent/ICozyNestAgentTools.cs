using CozyNest.Application.RealEstate;

namespace CozyNest.Application.Agent;

public interface ICozyNestAgentTools
{
    Task<IReadOnlyList<PropertyResponseDto>> SearchProperties(
        PropertyFilterQuery query,
        CancellationToken cancellationToken = default);

    Task<PropertyAnalysisResponseDto?> AnalyzePropertyPricing(
        string propertyId,
        CancellationToken cancellationToken = default);

    Task<NeighborhoodResponseDto?> GetNeighborhoodInsights(
        string neighborhoodId,
        CancellationToken cancellationToken = default);

    Task<PropertyComparisonResponseDto?> CompareProperties(
        IReadOnlyList<string> propertyIds,
        CancellationToken cancellationToken = default);

    Task<ViewingBookingDraftItem?> PrepareViewingBooking(
        string propertyId,
        DateTimeOffset? proposedDateTime = null,
        CancellationToken cancellationToken = default);
}
