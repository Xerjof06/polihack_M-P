using CozyNest.Application.Errors;

namespace CozyNest.Application.Leads;

public interface ILeadService
{
    Task<Outcome<IReadOnlyList<PreQualifiedLeadResponseDto>>> GetAll(
        string? status = null,
        CancellationToken cancellationToken = default);

    Task<Outcome<PreQualifiedLeadResponseDto>> Create(
        CreateLeadRequestDto request,
        CancellationToken cancellationToken = default);

    Task<Outcome<PreQualifiedLeadResponseDto>> UpdateStatus(
        string id,
        UpdateLeadStatusRequestDto request,
        CancellationToken cancellationToken = default);
}
