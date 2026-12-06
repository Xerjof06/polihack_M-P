using System.Text.Json;

using CozyNest.Domain.RealEstate;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CozyNest.Infrastructure.Persistence;

public static class CozyNestDbSeeder
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);

        using IServiceScope scope = services.CreateScope();
        CozyNestDbContext dbContext = scope.ServiceProvider.GetRequiredService<CozyNestDbContext>();

        if (dbContext.Database.IsRelational())
        {
            await dbContext.Database.MigrateAsync(cancellationToken);
        }
        else
        {
            await dbContext.Database.EnsureCreatedAsync(cancellationToken);
        }

        await SeedNeighborhoodsAsync(dbContext, cancellationToken);
        await SeedPropertiesAsync(dbContext, cancellationToken);
        await SeedPropertyImageEmbeddingsAsync(dbContext, cancellationToken);
    }

    private static async Task SeedNeighborhoodsAsync(CozyNestDbContext dbContext, CancellationToken cancellationToken)
    {
        string path = ResolveDatasetPath("cluj-neighborhoods.json");
        string json = await File.ReadAllTextAsync(path, cancellationToken);
        List<NeighborhoodSeedRecord>? items = JsonSerializer.Deserialize<List<NeighborhoodSeedRecord>>(json, _jsonOptions);

        if (items is null || items.Count == 0)
        {
            return;
        }

        HashSet<string> existingIds = await dbContext.Neighborhoods
            .Select(n => n.Id)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, cancellationToken);

        List<Neighborhood> entities =
        [
            .. items
                .Where(item => !existingIds.Contains(item.Id))
                .Select(item => new Neighborhood(
                    item.Id,
                    item.Name,
                    item.City,
                    item.AvgRentPerSqm,
                    item.AvgBuyPerSqm,
                    item.DevelopmentPotentialScore,
                    item.QuietnessScore,
                    item.TransitScore,
                    item.UpcomingProjects)),
        ];

        if (entities.Count == 0)
        {
            return;
        }

        await dbContext.Neighborhoods.AddRangeAsync(entities, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedPropertiesAsync(CozyNestDbContext dbContext, CancellationToken cancellationToken)
    {
        string path = ResolveDatasetPath("cluj-properties.json");
        string json = await File.ReadAllTextAsync(path, cancellationToken);
        List<PropertySeedRecord>? items = JsonSerializer.Deserialize<List<PropertySeedRecord>>(json, _jsonOptions);

        if (items is null || items.Count == 0)
        {
            return;
        }

        Dictionary<string, PropertyListing> existingById = await dbContext.Properties
            .ToDictionaryAsync(p => p.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);

        bool updatedExisting = false;

        foreach (PropertySeedRecord item in items)
        {
            if (existingById.TryGetValue(item.Id, out PropertyListing? existing)
                && !string.Equals(existing.Address, item.Address, StringComparison.Ordinal))
            {
                existing.UpdateAddress(item.Address);
                updatedExisting = true;
            }
        }

        List<PropertyListing> entities =
        [
            .. items
                .Where(item => !existingById.ContainsKey(item.Id))
                .Select(item => new PropertyListing(
                    item.Id,
                    item.Title,
                    item.Mode,
                    item.Price,
                    item.Sqm,
                    item.Rooms,
                    item.Floor,
                    item.TotalFloors,
                    item.HasElevator,
                    item.BuildYear,
                    item.NeighborhoodId,
                    item.Address,
                    item.Lat,
                    item.Lng,
                    item.HeatingType,
                    item.Insulated,
                    item.PetFriendly,
                    item.WorkFromHomeReady,
                    item.NaturalLightScore,
                    item.CozyScore,
                    item.VibeTags,
                    item.Images,
                    item.Description,
                    item.RedFlags,
                    item.OwnerContact)),
        ];

        if (entities.Count > 0)
        {
            await dbContext.Properties.AddRangeAsync(entities, cancellationToken);
        }

        if (entities.Count > 0 || updatedExisting)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task SeedPropertyImageEmbeddingsAsync(CozyNestDbContext dbContext, CancellationToken cancellationToken)
    {
        string? path = TryResolveDatasetPath("property-image-embeddings.json");

        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        string json = await File.ReadAllTextAsync(path, cancellationToken);
        List<PropertyImageEmbeddingSeedRecord>? items = JsonSerializer.Deserialize<List<PropertyImageEmbeddingSeedRecord>>(json, _jsonOptions);

        if (items is null || items.Count == 0)
        {
            return;
        }

        HashSet<string> existingIds = await dbContext.PropertyImageEmbeddings
            .Select(e => e.Id)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, cancellationToken);

        HashSet<string> validPropertyIds = await dbContext.Properties
            .Select(p => p.Id)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, cancellationToken);

        List<PropertyImageEmbedding> entities =
        [
            .. items
                .Where(item => !existingIds.Contains(item.Id)
                    && validPropertyIds.Contains(item.PropertyId)
                    && item.Embedding is { Count: > 0 })
                .Select(item => new PropertyImageEmbedding(
                    item.Id,
                    item.PropertyId,
                    item.ImageUrl,
                    item.RoomType,
                    item.VisualProfile,
                    item.ImageSha256,
                    item.Embedding)),
        ];

        if (entities.Count == 0)
        {
            return;
        }

        await dbContext.PropertyImageEmbeddings.AddRangeAsync(entities, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static string? TryResolveDatasetPath(string fileName)
    {
        string[] candidateRoots =
        [
            AppContext.BaseDirectory,
            Directory.GetCurrentDirectory(),
        ];

        foreach (string root in candidateRoots)
        {
            var directory = new DirectoryInfo(root);

            while (directory is not null)
            {
                string candidate = Path.Combine(directory.FullName, "shared", "datasets", fileName);

                if (File.Exists(candidate))
                {
                    return candidate;
                }

                directory = directory.Parent;
            }
        }

        return null;
    }

    private static string ResolveDatasetPath(string fileName)
    {
        string[] candidateRoots =
        [
            AppContext.BaseDirectory,
            Directory.GetCurrentDirectory(),
        ];

        foreach (string root in candidateRoots)
        {
            var directory = new DirectoryInfo(root);

            while (directory is not null)
            {
                string candidate = Path.Combine(directory.FullName, "shared", "datasets", fileName);

                if (File.Exists(candidate))
                {
                    return candidate;
                }

                directory = directory.Parent;
            }
        }

        throw new FileNotFoundException($"Could not locate shared dataset '{fileName}'.", fileName);
    }

    private sealed record NeighborhoodSeedRecord(
        string Id,
        string Name,
        string City,
        decimal AvgRentPerSqm,
        decimal AvgBuyPerSqm,
        int DevelopmentPotentialScore,
        int QuietnessScore,
        int TransitScore,
        IReadOnlyList<string> UpcomingProjects);

    private sealed record PropertySeedRecord(
        string Id,
        string Title,
        string Mode,
        decimal Price,
        int Sqm,
        int Rooms,
        int Floor,
        int TotalFloors,
        bool HasElevator,
        int BuildYear,
        string NeighborhoodId,
        string Address,
        double Lat,
        double Lng,
        string HeatingType,
        bool Insulated,
        bool PetFriendly,
        bool WorkFromHomeReady,
        int NaturalLightScore,
        int CozyScore,
        IReadOnlyList<string> VibeTags,
        IReadOnlyList<string> Images,
        string Description,
        IReadOnlyList<string> RedFlags,
        string OwnerContact);

    private sealed record PropertyImageEmbeddingSeedRecord(
        string Id,
        string PropertyId,
        string ImageUrl,
        string RoomType,
        string VisualProfile,
        string ImageSha256,
        IReadOnlyList<float> Embedding);
}
