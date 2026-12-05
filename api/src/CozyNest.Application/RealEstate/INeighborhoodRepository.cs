using CozyNest.Domain.RealEstate;

namespace CozyNest.Application.RealEstate;

public interface INeighborhoodRepository
{
    Task<IReadOnlyList<Neighborhood>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Neighborhood?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
}
