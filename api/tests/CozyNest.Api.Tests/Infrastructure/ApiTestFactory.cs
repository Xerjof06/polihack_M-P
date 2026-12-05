using CozyNest.Api.Controllers;
using CozyNest.Infrastructure.Persistence;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

namespace CozyNest.Api.Tests.Infrastructure;

public sealed class ApiTestFactory : WebApplicationFactory<HealthController>
{
    private const string DefaultPostgresConnection =
        "Host=localhost;Port=5432;Database=cozynest;Username=cozynest;Password=cozynest_dev";

    private readonly string _inMemoryDbName = $"CozyNestTestDb-{Guid.NewGuid():N}";
    private readonly string? _postgresConnectionString;
    private readonly string? _createdTestDatabaseName;
    private readonly string? _adminConnectionString;

    public ApiTestFactory()
        : this(openAiApiKey: string.Empty, geminiApiKey: string.Empty)
    {
    }

    internal ApiTestFactory(string openAiApiKey, string geminiApiKey = "")
    {
        OpenAiApiKey = openAiApiKey;
        GeminiApiKey = geminiApiKey;
        (_postgresConnectionString, _createdTestDatabaseName, _adminConnectionString) = ResolvePostgresTarget();
    }

    public string OpenAiApiKey { get; }

    public string GeminiApiKey { get; }

    public bool IsUsingPostgres => !string.IsNullOrWhiteSpace(_postgresConnectionString);

    public async Task<T> QueryDbAsync<T>(Func<CozyNestDbContext, Task<T>> query)
    {
        ArgumentNullException.ThrowIfNull(query);

        using IServiceScope scope = Services.CreateScope();
        CozyNestDbContext db = scope.ServiceProvider.GetRequiredService<CozyNestDbContext>();

        return await query(db);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        if (IsUsingPostgres)
        {
            builder.UseSetting("Database:Provider", "Postgres");
            builder.UseSetting("ConnectionStrings:DefaultConnection", _postgresConnectionString!);
        }
        else
        {
            builder.UseSetting("Database:Provider", "InMemory");
            builder.UseSetting("Database:InMemoryName", _inMemoryDbName);
        }

        builder.UseSetting("Gemini:ApiKey", GeminiApiKey);
        builder.UseSetting("OpenAI:ApiKey", OpenAiApiKey);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (!disposing || string.IsNullOrWhiteSpace(_createdTestDatabaseName) || string.IsNullOrWhiteSpace(_adminConnectionString))
        {
            return;
        }

        try
        {
            using var conn = new NpgsqlConnection(_adminConnectionString);
            conn.Open();

            using (var terminate = new NpgsqlCommand(
                $"SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = '{_createdTestDatabaseName}' AND pid <> pg_backend_pid();",
                conn))
            {
                terminate.ExecuteNonQuery();
            }

            using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{_createdTestDatabaseName}\";", conn);
            drop.ExecuteNonQuery();
        }
        catch (NpgsqlException)
        {
            // Best-effort cleanup of ephemeral test database.
        }
    }

    private static (string? ConnectionString, string? CreatedDbName, string? AdminConnectionString) ResolvePostgresTarget()
    {
        string configured = Environment.GetEnvironmentVariable("COZYNEST_TEST_DB_CONNECTION")
            ?? DefaultPostgresConnection;
        bool requirePostgres = string.Equals(
            Environment.GetEnvironmentVariable("COZYNEST_REQUIRE_POSTGRES"),
            "true",
            StringComparison.OrdinalIgnoreCase);

        try
        {
            var probeBuilder = new NpgsqlConnectionStringBuilder(configured)
            {
                Timeout = 2,
                CommandTimeout = 5,
            };

            using var probeConnection = new NpgsqlConnection(probeBuilder.ConnectionString);
            probeConnection.Open();

            string isolatedDbName = $"cozynest_test_{Guid.NewGuid():N}"[..31];

            try
            {
                using var createCmd = new NpgsqlCommand($"CREATE DATABASE \"{isolatedDbName}\";", probeConnection);
                createCmd.ExecuteNonQuery();

                var isolatedBuilder = new NpgsqlConnectionStringBuilder(configured)
                {
                    Database = isolatedDbName,
                };

                return (isolatedBuilder.ConnectionString, isolatedDbName, probeBuilder.ConnectionString);
            }
            catch (PostgresException)
            {
                // Role cannot create databases; use configured Postgres database directly.
                return (configured, null, null);
            }
        }
        catch (Exception ex) when (ex is NpgsqlException or TimeoutException or System.Net.Sockets.SocketException)
        {
            if (requirePostgres)
            {
                throw new InvalidOperationException(
                    $"COZYNEST_REQUIRE_POSTGRES=true, but PostgreSQL is unreachable with '{configured}': {ex.Message}",
                    ex);
            }

            return (null, null, null);
        }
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
