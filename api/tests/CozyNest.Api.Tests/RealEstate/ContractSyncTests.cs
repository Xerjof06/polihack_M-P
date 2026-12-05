using System.Text.Json;

using CozyNest.Api.Tests.Infrastructure;
using CozyNest.Domain.RealEstate;

namespace CozyNest.Api.Tests.RealEstate;

public sealed class ContractSyncTests
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    [Fact]
    public void SharedNeighborhoodsDatasetMatchesDomainSchema()
    {
        string targetPath = Path.Combine(
            ApiTestHost.FindRepositoryRoot(),
            "shared",
            "datasets",
            "cluj-neighborhoods.json");

        Assert.True(File.Exists(targetPath), $"Shared neighborhoods dataset was not found at: {targetPath}");

        string jsonContent = File.ReadAllText(targetPath);
        List<NeighborhoodSeed>? neighborhoods = JsonSerializer.Deserialize<List<NeighborhoodSeed>>(jsonContent, _jsonOptions);

        Assert.NotNull(neighborhoods);
        Assert.True(neighborhoods.Count >= 6);
        Assert.Contains(neighborhoods, n => n.City == "Cluj-Napoca");
        Assert.True(neighborhoods.Select(n => n.City).Distinct(StringComparer.OrdinalIgnoreCase).Count() >= 4);

        foreach (NeighborhoodSeed neighborhood in neighborhoods)
        {
            Assert.False(string.IsNullOrWhiteSpace(neighborhood.Id));
            Assert.False(string.IsNullOrWhiteSpace(neighborhood.Name));
            Assert.False(string.IsNullOrWhiteSpace(neighborhood.City));
            Assert.True(neighborhood.AvgRentPerSqm > 0);
            Assert.True(neighborhood.AvgBuyPerSqm > 0);
            Assert.NotEmpty(neighborhood.UpcomingProjects);
        }
    }

    [Fact]
    public void SharedPropertiesDatasetMatchesDomainSchemaAndDemoContrasts()
    {
        string targetPath = Path.Combine(
            ApiTestHost.FindRepositoryRoot(),
            "shared",
            "datasets",
            "cluj-properties.json");

        Assert.True(File.Exists(targetPath), $"Shared properties dataset was not found at: {targetPath}");

        string jsonContent = File.ReadAllText(targetPath);
        List<PropertySeed>? properties = JsonSerializer.Deserialize<List<PropertySeed>>(jsonContent, _jsonOptions);

        string neighborhoodsPath = Path.Combine(
            ApiTestHost.FindRepositoryRoot(),
            "shared",
            "datasets",
            "cluj-neighborhoods.json");
        List<NeighborhoodSeed>? neighborhoods = JsonSerializer.Deserialize<List<NeighborhoodSeed>>(
            File.ReadAllText(neighborhoodsPath),
            _jsonOptions);
        Assert.NotNull(neighborhoods);
        HashSet<string> validNeighborhoodIds = neighborhoods.Select(n => n.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.NotNull(properties);
        Assert.InRange(properties.Count, 25, 100);
        Assert.Contains(properties, p => p.Mode == ListingModes.Rent);
        Assert.Contains(properties, p => p.Mode == ListingModes.Buy);
        Assert.Contains(properties, p => p.VibeTags.Contains("outdated-furniture"));
        Assert.Contains(properties, p => p.RedFlags.Count >= 2);
        Assert.True(properties.Count(p => p.Rooms >= 4) >= 2);
        Assert.All(properties, p =>
        {
            Assert.Contains(p.NeighborhoodId, validNeighborhoodIds);
            Assert.NotEmpty(p.Images);
            Assert.All(p.Images, img => Assert.StartsWith("/images/properties/", img, StringComparison.Ordinal));
        });
    }

    private sealed record NeighborhoodSeed(
        string Id,
        string Name,
        string City,
        decimal AvgRentPerSqm,
        decimal AvgBuyPerSqm,
        IReadOnlyList<string> UpcomingProjects);

    private sealed record PropertySeed(
        string Id,
        string Title,
        string Mode,
        int Rooms,
        string NeighborhoodId,
        IReadOnlyList<string> Images,
        IReadOnlyList<string> VibeTags,
        IReadOnlyList<string> RedFlags);
}
