using CozyNest.Application.Errors;
using CozyNest.Application.RealEstate;
using CozyNest.Domain.RealEstate;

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

    public async Task<ViewingBookingDraftItem?> PrepareViewingBooking(
        string propertyId,
        DateTimeOffset? proposedDateTime = null,
        CancellationToken cancellationToken = default)
    {
        Outcome<PropertyAnalysisResponseDto> outcome = await propertyService.GetAnalysis(propertyId, cancellationToken);

        if (outcome.Refusal is not null)
        {
            return null;
        }

        PropertyAnalysisResponseDto analysis = outcome.Value;
        PropertyResponseDto property = analysis.Property;
        FairPriceAnalysisDto fairPrice = analysis.FairPrice;
        DateTimeOffset slot = proposedDateTime ?? DateTimeOffset.UtcNow.AddDays(1).Date.AddHours(17);

        string unit = string.Equals(property.Mode, ListingModes.Rent, StringComparison.Ordinal) ? "EUR/lună" : "EUR";
        decimal? suggestedPrice = fairPrice.DeltaPercent > 4m ? fairPrice.SuggestedNegotiationTarget : null;

        string message = suggestedPrice.HasValue
            ? $"Bună ziua! Sunt interesat(ă) de apartamentul „{property.Title}” din {property.NeighborhoodName}. Aș dori să programăm o vizionare. Având în vedere evaluarea pieței din zonă, am fi deschiși la o ofertă de {suggestedPrice.Value:0} {unit} pentru o colaborare serioasă pe termen lung."
            : $"Bună ziua! Sunt interesat(ă) de apartamentul „{property.Title}” din {property.NeighborhoodName} și aș dori să programăm o vizionare în intervalul propus.";

        return new ViewingBookingDraftItem(
            PropertyId: property.Id,
            PropertyTitle: property.Title,
            ListingPrice: property.Price,
            SuggestedPrice: suggestedPrice,
            ProposedDateTime: slot,
            MessageToOwner: message);
    }
}
