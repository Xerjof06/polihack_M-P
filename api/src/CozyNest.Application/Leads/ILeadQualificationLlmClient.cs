using CozyNest.Domain.Leads;
using CozyNest.Domain.RealEstate;

namespace CozyNest.Application.Leads;

public interface ILeadQualificationLlmClient
{
    Task<LeadQualificationResult?> QualifyLeadAsync(
        PropertyListing listing,
        Neighborhood neighborhood,
        CreateLeadRequestDto request,
        IReadOnlyList<LeadChatMessage> sanitizedTranscript,
        CancellationToken cancellationToken = default);
}
