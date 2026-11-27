namespace Bmw.Application.Health;

internal sealed class HealthService(IDatasetHealthProbe probe) : IHealthService
{
    private const string ServiceName = "BMW TechWorks PoliHack API";

    public async Task<HealthResponseDto> GetHealth(CancellationToken cancellationToken = default)
    {
        bool datasetsOk = await probe.CanReadDatasetsAsync(cancellationToken);
        string status = datasetsOk ? HealthStatuses.Healthy : HealthStatuses.Unhealthy;

        return new HealthResponseDto(
            Status: status,
            Service: ServiceName,
            Checks: new HealthChecksItem(status),
            Timestamp: DateTime.UtcNow);
    }
}
