using CozyNest.Application.Errors;
using CozyNest.Application.RealEstate;

namespace CozyNest.Application.Agent;

internal sealed class CozyNestAgentTools(
    IPropertyService propertyService,
    INeighborhoodService neighborhoodService) : ICozyNestAgentTools
{
    public Task<IReadOnlyList<PropertyResponseDto>> SearchProperties(
        PropertyFilterQuery query,
        CancellationToken cancellationToken = default) =>
        propertyService.Search(query, cancellationToken);

    public async Task<PropertyAnalysisResponseDto?> AnalyzePropertyPricing(
        string propertyId,
        CancellationToken cancellationToken = default)
    {
        Outcome<PropertyAnalysisResponseDto> outcome = await propertyService.GetAnalysis(propertyId, cancellationToken);

        return outcome.Refusal is null ? outcome.Value : null;
    }

    public async Task<NeighborhoodResponseDto?> GetNeighborhoodInsights(
        string neighborhoodId,
        CancellationToken cancellationToken = default)
    {
        Outcome<NeighborhoodResponseDto> outcome = await neighborhoodService.GetById(neighborhoodId, cancellationToken);

        return outcome.Refusal is null ? outcome.Value : null;
    }

    public async Task<PropertyComparisonResponseDto?> CompareProperties(
        IReadOnlyList<string> propertyIds,
        CancellationToken cancellationToken = default)
    {
        Outcome<PropertyComparisonResponseDto> outcome = await propertyService.Compare(
            new PropertyCompareRequestDto { PropertyIds = propertyIds },
            cancellationToken);

        return outcome.Refusal is null ? outcome.Value : null;
    }
}
