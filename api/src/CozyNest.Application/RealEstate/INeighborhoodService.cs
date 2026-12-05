using CozyNest.Application.Errors;

namespace CozyNest.Application.RealEstate;

public interface INeighborhoodService
{
    Task<IReadOnlyList<NeighborhoodResponseDto>> GetAll(CancellationToken cancellationToken = default);

    Task<Outcome<NeighborhoodResponseDto>> GetById(string id, CancellationToken cancellationToken = default);
}
