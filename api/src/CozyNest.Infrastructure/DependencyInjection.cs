using CozyNest.Application.Agent;
using CozyNest.Application.Health;
using CozyNest.Application.Leads;
using CozyNest.Application.RealEstate;
using CozyNest.Infrastructure.Ai;
using CozyNest.Infrastructure.Health;
using CozyNest.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CozyNest.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        string? provider = configuration["Database:Provider"];

        if (string.Equals(provider, "InMemory", StringComparison.OrdinalIgnoreCase))
        {
            string dbName = configuration["Database:InMemoryName"] ?? "CozyNestTestDb";
            services.AddDbContext<CozyNestDbContext>(options => options.UseInMemoryDatabase(dbName));
        }
        else
        {
            string connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Host=localhost;Port=5432;Database=cozynest;Username=cozynest;Password=cozynest_dev";

            services.AddDbContext<CozyNestDbContext>(options => options.UseNpgsql(connectionString));
        }

        services.AddScoped<INeighborhoodRepository, NeighborhoodRepository>();
        services.AddScoped<IPropertyRepository, PropertyRepository>();
        services.AddScoped<ILeadRepository, LeadRepository>();
        services.AddScoped<IPropertyImageEmbeddingRepository, PropertyImageEmbeddingRepository>();
        services.AddScoped<IDatabaseHealthProbe, DatabaseHealthProbe>();
        services.AddScoped<IPropertyImageMatcher, PropertyImageMatcher>();
        services.AddScoped<IAgentLlmClient, OpenAiAgentLlmClient>();
        services.AddScoped<ILeadQualificationLlmClient, GeminiOrOpenAiLeadQualificationClient>();

        return services;
    }
}
