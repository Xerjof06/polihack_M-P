using System.Text.Json;

using CozyNest.Domain.Leads;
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
            await BaselineInitialMigrationIfNeededAsync(dbContext, cancellationToken);
            await dbContext.Database.MigrateAsync(cancellationToken);
        }
        else
        {
            await dbContext.Database.EnsureCreatedAsync(cancellationToken);
        }

        await SeedNeighborhoodsAsync(dbContext, cancellationToken);
        await SeedPropertiesAsync(dbContext, cancellationToken);
        await SeedDemoLeadsAsync(dbContext, cancellationToken);
        await SeedPropertyImageEmbeddingsAsync(dbContext, cancellationToken);
    }

    private static async Task BaselineInitialMigrationIfNeededAsync(
        CozyNestDbContext dbContext,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(dbContext.Database.ProviderName, "Npgsql.EntityFrameworkCore.PostgreSQL", StringComparison.Ordinal))
        {
            return;
        }

        const string sql = """
            DO $$
            BEGIN
                IF to_regclass('public.neighborhoods') IS NOT NULL
                   AND to_regclass('public.properties') IS NOT NULL THEN
                    CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
                        "MigrationId" character varying(150) NOT NULL,
                        "ProductVersion" character varying(32) NOT NULL,
                        CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
                    );

                    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
                    VALUES ('20261205120000_InitialCreate', '10.0.1')
                    ON CONFLICT ("MigrationId") DO NOTHING;

                    CREATE INDEX IF NOT EXISTS "IX_properties_neighborhood_id"
                        ON properties (neighborhood_id);
                END IF;
            END $$;
            """;

        await dbContext.Database.ExecuteSqlRawAsync(sql, cancellationToken);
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

    private static async Task SeedDemoLeadsAsync(CozyNestDbContext dbContext, CancellationToken cancellationToken)
    {
        if (await dbContext.Leads.AnyAsync(cancellationToken))
        {
            return;
        }

        HashSet<string> existingPropertyIds = await dbContext.Properties
            .Select(p => p.Id)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, cancellationToken);

        DateTimeOffset baseTime = DateTimeOffset.UtcNow;

        PreQualifiedLead[] candidates =
        [
            new(
                id: "lead-demo-01",
                propertyId: "prop-cj-01",
                clientName: "Alex Popescu",
                clientPhone: "+40 745 218 490",
                clientEmail: "alex.popescu@example.com",
                preferredMoveIn: "Din ianuarie",
                clientNote: "Pot veni la vizionare după ora 17:30 în timpul săptămânii.",
                budgetMaxEur: 650m,
                desiredRooms: 2,
                keyPreferences: ["Pet-friendly", "Aproape de parc", "Birou WFH", "Centrală proprie"],
                readinessLabel: "Gata de vizionare",
                matchScore: 92,
                aiSummary: "Alex caută un apartament de 2 camere de închiriat în Gheorgheni cu buget de 650 €, aproape de Iulius Parc și cu mutare din ianuarie. Are un cățel de talie mică, lucrează remote și apreciază lumina naturală și centrala proprie.",
                chatTranscript:
                [
                    new LeadChatMessage("user", "Caut un apartament de 2 camere de închiriat în Gheorgheni, maxim 650 €, să accepte animale de companie.", baseTime.AddHours(-3).AddMinutes(-12)),
                    new LeadChatMessage("assistant", "Am găsit opțiuni luminoase în Gheorgheni, lângă Iulius Parc, toate cu centrală proprie și pet-friendly.", baseTime.AddHours(-3).AddMinutes(-11)),
                    new LeadChatMessage("user", "Lucrez de acasă și vreau să mă mut din ianuarie. Apartamentul de pe Vaida Voevod arată foarte bine.", baseTime.AddHours(-3).AddMinutes(-9)),
                    new LeadChatMessage("assistant", "Este la 620 €, are birou separat, balcon deschis și geam la baie — se încadrează excelent în bugetul tău.", baseTime.AddHours(-3).AddMinutes(-8)),
                ],
                status: LeadStatuses.New,
                createdAtUtc: baseTime.AddHours(-2)),
            new(
                id: "lead-demo-02",
                propertyId: "prop-cj-06",
                clientName: "Ioana Mureșan",
                clientPhone: "+40 723 894 112",
                clientEmail: "ioana.muresan@example.com",
                preferredMoveIn: "Luna viitoare",
                clientNote: "Interesată de contract pe minim 12 luni.",
                budgetMaxEur: 700m,
                desiredRooms: 2,
                keyPreferences: ["Zonă liniștită", "Aproape de parc", "Centrală proprie", "Mobilat modern"],
                readinessLabel: "Gata de vizionare",
                matchScore: 88,
                aiSummary: "Ioana dorește un apartament liniștit de 2 camere în Grigorescu, în buget de 700 €, pentru mutare luna viitoare. Preferă finisaje calde, aproape de Parcul Rozelor și contract pe termen lung.",
                chatTranscript:
                [
                    new LeadChatMessage("user", "Vreau o chirie liniștită cu 2 camere în Grigorescu, buget până în 700 €.", baseTime.AddHours(-6).AddMinutes(-15)),
                    new LeadChatMessage("assistant", "Îți recomand apartamentul renovat de lângă Parcul Rozelor, la 650 € cu orientare spre curte interioară.", baseTime.AddHours(-6).AddMinutes(-14)),
                    new LeadChatMessage("user", "Are centrală proprie și costuri mici iarna?", baseTime.AddHours(-6).AddMinutes(-10)),
                    new LeadChatMessage("assistant", "Da, are centrală proprie și izolație termică, cu utilități de iarnă estimate sub media zonei.", baseTime.AddHours(-6).AddMinutes(-9)),
                ],
                status: LeadStatuses.New,
                createdAtUtc: baseTime.AddHours(-5)),
            new(
                id: "lead-demo-03",
                propertyId: "prop-cj-17",
                clientName: "Andrei Ionescu",
                clientPhone: "+40 751 402 778",
                clientEmail: null,
                preferredMoveIn: "Imediat (credit pre-aprobat)",
                clientNote: "Avem pre-aprobare bancară, putem semna rapid dacă actele sunt în regulă.",
                budgetMaxEur: 180000m,
                desiredRooms: 2,
                keyPreferences: ["Credit pre-aprobat", "Bloc nou", "Cu lift", "Centrală proprie"],
                readinessLabel: "Gata de vizionare",
                matchScore: 94,
                aiSummary: "Andrei caută un apartament de 2 camere de cumpărat lângă Iulius Parc până în 180.000 €, cu credit bancar deja pre-aprobat. Prioritatea lui este un bloc nou cu lift, fără semnale de risc în acte.",
                chatTranscript:
                [
                    new LeadChatMessage("user", "Caut să cumpăr 2 camere în Gheorgheni până în 180.000 €, bloc cu lift.", baseTime.AddDays(-1).AddMinutes(-20)),
                    new LeadChatMessage("assistant", "Apartamentul scandinav de lângă Iulius Parc (172.000 €, 54 mp) are lift și zero semnale de risc.", baseTime.AddDays(-1).AddMinutes(-19)),
                    new LeadChatMessage("user", "Prețul pe mp este corect față de zona Gheorgheni?", baseTime.AddDays(-1).AddMinutes(-15)),
                    new LeadChatMessage("assistant", "Da, 3.185 €/mp este ușor sub mediana cartierului pentru construcții recente lângă parc.", baseTime.AddDays(-1).AddMinutes(-14)),
                ],
                status: LeadStatuses.Contacted,
                createdAtUtc: baseTime.AddDays(-1)),
        ];

        List<PreQualifiedLead> validLeads =
        [
            .. candidates.Where(lead => existingPropertyIds.Contains(lead.PropertyId)),
        ];

        if (validLeads.Count > 0)
        {
            await dbContext.Leads.AddRangeAsync(validLeads, cancellationToken);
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
