using Bmw.Application.Diagnostics;
using Bmw.Application.Health;

namespace Bmw.Infrastructure.Health;

internal sealed class DatasetHealthProbe(
    ICarDataDatasetProvider vehicleProvider,
    IKnowledgeBaseProvider knowledgeBaseProvider) : IDatasetHealthProbe
{
    public Task<bool> CanReadDatasetsAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        bool ok = vehicleProvider.GetVehicles().Count > 0
            && knowledgeBaseProvider.GetArticles().Count > 0;

        return Task.FromResult(ok);
    }
}
