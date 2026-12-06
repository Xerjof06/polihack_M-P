using CozyNest.Application.RealEstate;
using CozyNest.Domain.RealEstate;

using Microsoft.EntityFrameworkCore;

namespace CozyNest.Infrastructure.Persistence;

internal sealed class PropertyImageEmbeddingRepository(CozyNestDbContext dbContext) : IPropertyImageEmbeddingRepository
{
    public async Task<IReadOnlyList<PropertyImageEmbedding>> GetByPropertyIdsAsync(
        IReadOnlyCollection<string> propertyIds,
        CancellationToken cancellationToken = default)
    {
        if (propertyIds.Count == 0)
        {
            return [];
        }

        List<string> ids = [.. propertyIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.OrdinalIgnoreCase)];

        if (ids.Count == 0)
        {
            return [];
        }

        return await dbContext.PropertyImageEmbeddings
            .AsNoTracking()
            .Where(e => ids.Contains(e.PropertyId))
            .ToListAsync(cancellationToken);
    }
}

