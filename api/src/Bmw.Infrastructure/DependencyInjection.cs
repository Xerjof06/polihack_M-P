using Bmw.Application.Diagnostics;
using Bmw.Application.Health;
using Bmw.Infrastructure.Ai;
using Bmw.Infrastructure.Datasets;
using Bmw.Infrastructure.Health;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Bmw.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddSingleton<ICarDataDatasetProvider, JsonCarDataDatasetProvider>();
        services.AddSingleton<IKnowledgeBaseProvider, JsonKnowledgeBaseProvider>();
        services.AddSingleton<IDatasetHealthProbe, DatasetHealthProbe>();
        services.AddScoped<IAiCompletionClient, OpenAiCompletionClient>();

        return services;
    }
}
