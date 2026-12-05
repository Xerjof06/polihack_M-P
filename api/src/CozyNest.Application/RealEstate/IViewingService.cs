using CozyNest.Application.Errors;

namespace CozyNest.Application.RealEstate;

public interface IViewingService
{
    Task<IReadOnlyList<ViewingRequestResponseDto>> GetAll(CancellationToken cancellationToken = default);

    Task<Outcome<ViewingRequestResponseDto>> Create(
        CreateViewingRequestDto request,
        CancellationToken cancellationToken = default);

    Task ResetAll(CancellationToken cancellationToken = default);
}
