using CozyNest.Application.RealEstate;
using CozyNest.Domain.RealEstate;

using Microsoft.EntityFrameworkCore;

namespace CozyNest.Infrastructure.Persistence;

internal sealed class NeighborhoodRepository(CozyNestDbContext dbContext) : INeighborhoodRepository
{
    public async Task<IReadOnlyList<Neighborhood>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Neighborhoods
            .AsNoTracking()
            .OrderBy(n => n.Name)
            .ToListAsync(cancellationToken);

    public Task<Neighborhood?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        dbContext.Neighborhoods
            .AsNoTracking()
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);
}
