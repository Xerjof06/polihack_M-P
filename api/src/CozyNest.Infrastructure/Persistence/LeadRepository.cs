using CozyNest.Application.Leads;
using CozyNest.Domain.Leads;

using Microsoft.EntityFrameworkCore;

namespace CozyNest.Infrastructure.Persistence;

internal sealed class LeadRepository(CozyNestDbContext dbContext) : ILeadRepository
{
    public async Task<IReadOnlyList<PreQualifiedLead>> GetAllAsync(
        string? status = null,
        CancellationToken cancellationToken = default)
    {
        IQueryable<PreQualifiedLead> query = dbContext.Leads
            .AsNoTracking()
            .Include(l => l.Property)
            .ThenInclude(p => p!.Neighborhood);

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(l => l.Status == status);
        }

        List<PreQualifiedLead> items = await query.ToListAsync(cancellationToken);

        return [.. items.OrderByDescending(l => l.CreatedAtUtc)];
    }

    public Task<PreQualifiedLead?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        dbContext.Leads
            .Include(l => l.Property)
            .ThenInclude(p => p!.Neighborhood)
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

    public async Task AddAsync(PreQualifiedLead lead, CancellationToken cancellationToken = default) =>
        await dbContext.Leads.AddAsync(lead, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
