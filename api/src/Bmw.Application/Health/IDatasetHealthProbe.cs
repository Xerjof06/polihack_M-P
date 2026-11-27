namespace Bmw.Application.Health;

public interface IDatasetHealthProbe
{
    Task<bool> CanReadDatasetsAsync(CancellationToken cancellationToken = default);
}
