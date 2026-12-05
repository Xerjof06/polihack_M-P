using CozyNest.Api.Controllers;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CozyNest.Api.Tests.Infrastructure;

public sealed class ApiTestFactory : WebApplicationFactory<HealthController>
{
    private readonly string _dbName = $"CozyNestTestDb-{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Database:Provider", "InMemory");
        builder.UseSetting("Database:InMemoryName", _dbName);
        builder.UseSetting("OpenAI:ApiKey", string.Empty);
    }
}

internal static class ApiTestHost
{
    public static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "api", "CozyNest.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("No folder holding api/CozyNest.slnx above " + AppContext.BaseDirectory);
    }

    public static string ApiFolder => Path.Combine(FindRepositoryRoot(), "api");
}
