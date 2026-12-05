using CozyNest.Application.Health;
using CozyNest.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CozyNest.Infrastructure.Health;

internal sealed class DatabaseHealthProbe(CozyNestDbContext dbContext) : IDatabaseHealthProbe
{
    public async Task<bool> CanConnectAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.Database.CanConnectAsync(cancellationToken)
                && await dbContext.Properties.AnyAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return false;
        }
    }
}
