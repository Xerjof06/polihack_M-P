using CozyNest.Domain.RealEstate;

namespace CozyNest.Application.RealEstate;

public interface IPropertyRepository
{
    Task<IReadOnlyList<PropertyListing>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<PropertyListing?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
}
