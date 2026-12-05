using CozyNest.Application.Errors;

namespace CozyNest.Application.RealEstate;

public interface IPropertyService
{
    Task<IReadOnlyList<PropertyResponseDto>> Search(
        PropertyFilterQuery query,
        CancellationToken cancellationToken = default);

    Task<Outcome<PropertyResponseDto>> GetById(
        string id,
        CancellationToken cancellationToken = default);

    Task<Outcome<PropertyAnalysisResponseDto>> GetAnalysis(
        string id,
        CancellationToken cancellationToken = default);

    Task<Outcome<PropertyComparisonResponseDto>> Compare(
        PropertyCompareRequestDto request,
        CancellationToken cancellationToken = default);
}
