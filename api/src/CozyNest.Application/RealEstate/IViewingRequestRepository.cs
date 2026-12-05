using CozyNest.Domain.RealEstate;

namespace CozyNest.Application.RealEstate;

public interface IViewingRequestRepository
{
    Task<IReadOnlyList<ViewingRequest>> GetAllAsync(CancellationToken cancellationToken = default);

    Task AddAsync(ViewingRequest viewingRequest, CancellationToken cancellationToken = default);

    Task DeleteAllAsync(CancellationToken cancellationToken = default);
}
