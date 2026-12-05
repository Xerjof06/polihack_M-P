namespace CozyNest.Application.Health;

internal sealed class HealthService(IDatabaseHealthProbe probe) : IHealthService
{
    private const string ServiceName = "CozyNest Real Estate Agent API";

    public async Task<HealthResponseDto> GetHealth(CancellationToken cancellationToken = default)
    {
        bool databaseOk = await probe.CanConnectAsync(cancellationToken);
        string status = databaseOk ? HealthStatuses.Healthy : HealthStatuses.Unhealthy;

        return new HealthResponseDto(
            Status: status,
            Service: ServiceName,
            Checks: new HealthChecksItem(status),
            Timestamp: DateTime.UtcNow);
    }
}
