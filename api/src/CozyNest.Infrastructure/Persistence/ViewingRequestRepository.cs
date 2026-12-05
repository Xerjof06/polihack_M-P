using CozyNest.Application.RealEstate;
using CozyNest.Domain.RealEstate;

using Microsoft.EntityFrameworkCore;

namespace CozyNest.Infrastructure.Persistence;

internal sealed class ViewingRequestRepository(CozyNestDbContext dbContext) : IViewingRequestRepository
{
    public async Task<IReadOnlyList<ViewingRequest>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.ViewingRequests
            .AsNoTracking()
            .OrderByDescending(v => v.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(ViewingRequest viewingRequest, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(viewingRequest);

        await dbContext.ViewingRequests.AddAsync(viewingRequest, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAllAsync(CancellationToken cancellationToken = default)
    {
        List<ViewingRequest> existing = await dbContext.ViewingRequests.ToListAsync(cancellationToken);

        if (existing.Count == 0)
        {
            return;
        }

        dbContext.ViewingRequests.RemoveRange(existing);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
