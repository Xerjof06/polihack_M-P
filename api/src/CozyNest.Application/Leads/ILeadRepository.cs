using CozyNest.Domain.Leads;

namespace CozyNest.Application.Leads;

public interface ILeadRepository
{
    Task<IReadOnlyList<PreQualifiedLead>> GetAllAsync(string? status = null, CancellationToken cancellationToken = default);

    Task<PreQualifiedLead?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task AddAsync(PreQualifiedLead lead, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
