using CozyNest.Application.RealEstate;
using CozyNest.Domain.RealEstate;

using Microsoft.EntityFrameworkCore;

namespace CozyNest.Infrastructure.Persistence;

internal sealed class PropertyRepository(CozyNestDbContext dbContext) : IPropertyRepository
{
    public async Task<IReadOnlyList<PropertyListing>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Properties
            .AsNoTracking()
            .OrderBy(p => p.Id)
            .ToListAsync(cancellationToken);

    public Task<PropertyListing?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        dbContext.Properties
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
}
