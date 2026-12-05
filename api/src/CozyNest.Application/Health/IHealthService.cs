namespace CozyNest.Application.Health;

public interface IHealthService
{
    Task<HealthResponseDto> GetHealth(CancellationToken cancellationToken = default);
}
