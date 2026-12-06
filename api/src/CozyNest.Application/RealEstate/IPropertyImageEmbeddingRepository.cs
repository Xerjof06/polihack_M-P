using CozyNest.Domain.RealEstate;

namespace CozyNest.Application.RealEstate;

public interface IPropertyImageEmbeddingRepository
{
    Task<IReadOnlyList<PropertyImageEmbedding>> GetByPropertyIdsAsync(
        IReadOnlyCollection<string> propertyIds,
        CancellationToken cancellationToken = default);
}

