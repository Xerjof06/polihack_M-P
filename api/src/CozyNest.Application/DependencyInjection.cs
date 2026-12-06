using CozyNest.Application.Agent;
using CozyNest.Application.Health;
using CozyNest.Application.Leads;
using CozyNest.Application.RealEstate;

using Microsoft.Extensions.DependencyInjection;

namespace CozyNest.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<IHealthService, HealthService>();
        services.AddScoped<IFairPriceService, FairPriceService>();
        services.AddScoped<ITrueCostService, TrueCostService>();
        services.AddScoped<IPropertyService, PropertyService>();
        services.AddScoped<INeighborhoodService, NeighborhoodService>();
        services.AddScoped<ILeadService, LeadService>();
        services.AddScoped<ICozyNestAgentTools, CozyNestAgentTools>();
        services.AddScoped<ICozyNestAgentOrchestrator, CozyNestAgentOrchestrator>();

        return services;
    }
}
