namespace CozyNest.Application.Health;

public interface IDatabaseHealthProbe
{
    Task<bool> CanConnectAsync(CancellationToken cancellationToken = default);
}
