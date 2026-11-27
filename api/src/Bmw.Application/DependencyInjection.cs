using Bmw.Application.Diagnostics;
using Bmw.Application.Health;

using Microsoft.Extensions.DependencyInjection;

namespace Bmw.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<IHealthService, HealthService>();
        services.AddScoped<IBmwMcpToolbox, BmwMcpToolbox>();
        services.AddScoped<IDiagnosticsService, DiagnosticsService>();

        return services;
    }
}
