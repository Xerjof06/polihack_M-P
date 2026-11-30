using System.Text.Json;

using Bmw.Api.Tests.Infrastructure;
using Bmw.Domain.Diagnostics;

namespace Bmw.Api.Tests.Diagnostics;

public sealed class ContractSyncTests
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    [Fact]
    public void SharedCarDataDatasetMatchesDomainSchema()
    {
        string targetPath = Path.Combine(
            ApiTestHost.FindRepositoryRoot(),
            "shared",
            "datasets",
            "cardata-telemetry.json");

        Assert.True(File.Exists(targetPath), $"Shared CarData dataset was not found at: {targetPath}");

        string jsonContent = File.ReadAllText(targetPath);
        List<CarDataVehicleProfile>? vehicles = JsonSerializer.Deserialize<List<CarDataVehicleProfile>>(jsonContent, _jsonOptions);

        Assert.NotNull(vehicles);
        Assert.True(vehicles.Count >= 3);

        foreach (CarDataVehicleProfile vehicle in vehicles)
        {
            Assert.False(string.IsNullOrWhiteSpace(vehicle.Id));
            Assert.False(string.IsNullOrWhiteSpace(vehicle.Model));
            Assert.False(string.IsNullOrWhiteSpace(vehicle.OsVersion));
            Assert.False(string.IsNullOrWhiteSpace(vehicle.Country));
            Assert.Equal(50, vehicle.CarDataQuotaLimit);
        }
    }

    [Fact]
    public void SharedKnowledgeBaseDatasetMatchesDomainSchema()
    {
        string targetPath = Path.Combine(
            ApiTestHost.FindRepositoryRoot(),
            "shared",
            "datasets",
            "bmw-knowledge-base.json");

        Assert.True(File.Exists(targetPath), $"Shared Knowledge Base dataset was not found at: {targetPath}");

        string jsonContent = File.ReadAllText(targetPath);
        List<KnowledgeBaseArticle>? articles = JsonSerializer.Deserialize<List<KnowledgeBaseArticle>>(jsonContent, _jsonOptions);

        Assert.NotNull(articles);
        Assert.True(articles.Count >= 4);

        foreach (KnowledgeBaseArticle article in articles)
        {
            Assert.False(string.IsNullOrWhiteSpace(article.Id));
            Assert.False(string.IsNullOrWhiteSpace(article.Title));
            Assert.False(string.IsNullOrWhiteSpace(article.RootCause));
            Assert.NotEmpty(article.ResolutionSteps);
        }
    }
}
