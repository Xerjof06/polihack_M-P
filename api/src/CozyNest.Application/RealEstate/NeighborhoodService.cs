using CozyNest.Application.Errors;
using CozyNest.Domain.RealEstate;

namespace CozyNest.Application.RealEstate;

internal sealed class NeighborhoodService(INeighborhoodRepository neighborhoodRepository) : INeighborhoodService
{
    public async Task<IReadOnlyList<NeighborhoodResponseDto>> GetAll(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Neighborhood> neighborhoods = await neighborhoodRepository.GetAllAsync(cancellationToken);

        return [.. neighborhoods.Select(RealEstateMapper.ToDto)];
    }

    public async Task<Outcome<NeighborhoodResponseDto>> GetById(string id, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return new(new Refusal(ErrorCode.NeighborhoodNotFound));
        }

        Neighborhood? neighborhood = await neighborhoodRepository.GetByIdAsync(id, cancellationToken);

        return neighborhood is null
            ? new(new Refusal(ErrorCode.NeighborhoodNotFound))
            : new(RealEstateMapper.ToDto(neighborhood));
    }
}
