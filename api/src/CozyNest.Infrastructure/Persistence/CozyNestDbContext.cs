using System.Text.Json;

using CozyNest.Domain.Leads;
using CozyNest.Domain.RealEstate;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CozyNest.Infrastructure.Persistence;

public sealed class CozyNestDbContext(DbContextOptions<CozyNestDbContext> options) : DbContext(options)
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    public DbSet<Neighborhood> Neighborhoods => Set<Neighborhood>();

    public DbSet<PropertyListing> Properties => Set<PropertyListing>();

    public DbSet<PreQualifiedLead> Leads => Set<PreQualifiedLead>();

    public DbSet<PropertyImageEmbedding> PropertyImageEmbeddings => Set<PropertyImageEmbedding>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        bool isNpgsql = string.Equals(Database.ProviderName, "Npgsql.EntityFrameworkCore.PostgreSQL", StringComparison.Ordinal);

        ConfigureNeighborhood(modelBuilder.Entity<Neighborhood>(), isNpgsql);
        ConfigureProperty(modelBuilder.Entity<PropertyListing>(), isNpgsql);
        ConfigureLead(modelBuilder.Entity<PreQualifiedLead>(), isNpgsql);
        ConfigurePropertyImageEmbedding(modelBuilder.Entity<PropertyImageEmbedding>(), isNpgsql);
    }

    private static void ConfigureNeighborhood(EntityTypeBuilder<Neighborhood> entity, bool isNpgsql)
    {
        entity.ToTable("neighborhoods");
        entity.HasKey(n => n.Id);

        entity.Property(n => n.Id).HasColumnName("id").IsRequired();
        entity.Property(n => n.Name).HasColumnName("name").IsRequired();
        entity.Property(n => n.City).HasColumnName("city").IsRequired();
        entity.Property(n => n.AvgRentPerSqm).HasColumnName("avg_rent_per_sqm").HasPrecision(10, 2);
        entity.Property(n => n.AvgBuyPerSqm).HasColumnName("avg_buy_per_sqm").HasPrecision(10, 2);
        entity.Property(n => n.DevelopmentPotentialScore).HasColumnName("development_potential_score");
        entity.Property(n => n.QuietnessScore).HasColumnName("quietness_score");
        entity.Property(n => n.TransitScore).HasColumnName("transit_score");

        PropertyBuilder<IReadOnlyList<string>> upcoming = entity.Property(n => n.UpcomingProjects)
            .HasColumnName("upcoming_projects")
            .HasConversion(StringListConverter(), StringListComparer());

        if (isNpgsql)
        {
            upcoming.HasColumnType("jsonb");
        }
    }

    private static void ConfigureProperty(EntityTypeBuilder<PropertyListing> entity, bool isNpgsql)
    {
        entity.ToTable("properties");
        entity.HasKey(p => p.Id);

        entity.Property(p => p.Id).HasColumnName("id").IsRequired();
        entity.Property(p => p.Title).HasColumnName("title").IsRequired();
        entity.Property(p => p.Mode).HasColumnName("mode").IsRequired();
        entity.Property(p => p.Price).HasColumnName("price").HasPrecision(12, 2);
        entity.Property(p => p.Sqm).HasColumnName("sqm");
        entity.Property(p => p.Rooms).HasColumnName("rooms");
        entity.Property(p => p.Floor).HasColumnName("floor");
        entity.Property(p => p.TotalFloors).HasColumnName("total_floors");
        entity.Property(p => p.HasElevator).HasColumnName("has_elevator");
        entity.Property(p => p.BuildYear).HasColumnName("build_year");
        entity.Property(p => p.NeighborhoodId).HasColumnName("neighborhood_id").IsRequired();
        entity.Property(p => p.Address).HasColumnName("address").IsRequired();
        entity.Property(p => p.Lat).HasColumnName("lat");
        entity.Property(p => p.Lng).HasColumnName("lng");
        entity.Property(p => p.HeatingType).HasColumnName("heating_type").IsRequired();
        entity.Property(p => p.Insulated).HasColumnName("insulated");
        entity.Property(p => p.PetFriendly).HasColumnName("pet_friendly");
        entity.Property(p => p.WorkFromHomeReady).HasColumnName("work_from_home_ready");
        entity.Property(p => p.NaturalLightScore).HasColumnName("natural_light_score");
        entity.Property(p => p.CozyScore).HasColumnName("cozy_score");
        entity.Property(p => p.Description).HasColumnName("description").IsRequired();
        entity.Property(p => p.OwnerContact).HasColumnName("owner_contact").IsRequired();

        PropertyBuilder<IReadOnlyList<string>> vibeTags = entity.Property(p => p.VibeTags)
            .HasColumnName("vibe_tags")
            .HasConversion(StringListConverter(), StringListComparer());
        PropertyBuilder<IReadOnlyList<string>> images = entity.Property(p => p.Images)
            .HasColumnName("images")
            .HasConversion(StringListConverter(), StringListComparer());
        PropertyBuilder<IReadOnlyList<string>> redFlags = entity.Property(p => p.RedFlags)
            .HasColumnName("red_flags")
            .HasConversion(StringListConverter(), StringListComparer());

        if (isNpgsql)
        {
            vibeTags.HasColumnType("jsonb");
            images.HasColumnType("jsonb");
            redFlags.HasColumnType("jsonb");
        }

        entity.HasOne(p => p.Neighborhood)
            .WithMany()
            .HasForeignKey(p => p.NeighborhoodId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigurePropertyImageEmbedding(EntityTypeBuilder<PropertyImageEmbedding> entity, bool isNpgsql)
    {
        entity.ToTable("property_image_embeddings");
        entity.HasKey(e => e.Id);

        entity.Property(e => e.Id).HasColumnName("id").IsRequired();
        entity.Property(e => e.PropertyId).HasColumnName("property_id").IsRequired();
        entity.Property(e => e.ImageUrl).HasColumnName("image_url").IsRequired();
        entity.Property(e => e.RoomType).HasColumnName("room_type").IsRequired();
        entity.Property(e => e.VisualProfile).HasColumnName("visual_profile").IsRequired();
        entity.Property(e => e.ImageSha256).HasColumnName("image_sha256").IsRequired();

        PropertyBuilder<IReadOnlyList<float>> embedding = entity.Property(e => e.Embedding)
            .HasColumnName("embedding")
            .HasConversion(FloatListConverter(), FloatListComparer());

        if (isNpgsql)
        {
            embedding.HasColumnType("jsonb");
        }

        entity.HasIndex(e => e.PropertyId);
        entity.HasIndex(e => e.ImageSha256);

        entity.HasOne(e => e.Property)
            .WithMany()
            .HasForeignKey(e => e.PropertyId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static ValueConverter<IReadOnlyList<float>, string> FloatListConverter() =>
        new(
            list => JsonSerializer.Serialize(list, _jsonOptions),
            json => string.IsNullOrWhiteSpace(json)
                ? Array.Empty<float>()
                : JsonSerializer.Deserialize<float[]>(json, _jsonOptions) ?? Array.Empty<float>());

    private static ValueComparer<IReadOnlyList<float>> FloatListComparer() =>
        new(
            (left, right) => (left ?? Array.Empty<float>()).SequenceEqual(right ?? Array.Empty<float>()),
            list => list.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.GetHashCode())),
            list => list.ToArray());

    private static ValueConverter<IReadOnlyList<string>, string> StringListConverter() =>
        new(
            list => JsonSerializer.Serialize(list, _jsonOptions),
            json => string.IsNullOrWhiteSpace(json)
                ? Array.Empty<string>()
                : JsonSerializer.Deserialize<string[]>(json, _jsonOptions) ?? Array.Empty<string>());

    private static ValueComparer<IReadOnlyList<string>> StringListComparer() =>
        new(
            (left, right) => (left ?? Array.Empty<string>()).SequenceEqual(right ?? Array.Empty<string>(), StringComparer.Ordinal),
            list => list.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.GetHashCode(StringComparison.Ordinal))),
            list => list.ToArray());

    private static void ConfigureLead(EntityTypeBuilder<PreQualifiedLead> entity, bool isNpgsql)
    {
        entity.ToTable("leads");
        entity.HasKey(l => l.Id);

        entity.Property(l => l.Id).HasColumnName("id").IsRequired();
        entity.Property(l => l.PropertyId).HasColumnName("property_id").IsRequired();
        entity.Property(l => l.ClientName).HasColumnName("client_name").IsRequired();
        entity.Property(l => l.ClientPhone).HasColumnName("client_phone");
        entity.Property(l => l.ClientEmail).HasColumnName("client_email");
        entity.Property(l => l.PreferredMoveIn).HasColumnName("preferred_move_in");
        entity.Property(l => l.ClientNote).HasColumnName("client_note");
        entity.Property(l => l.BudgetMaxEur).HasColumnName("budget_max_eur").HasPrecision(12, 2);
        entity.Property(l => l.DesiredRooms).HasColumnName("desired_rooms");
        entity.Property(l => l.ReadinessLabel).HasColumnName("readiness_label").IsRequired();
        entity.Property(l => l.MatchScore).HasColumnName("match_score");
        entity.Property(l => l.AiSummary).HasColumnName("ai_summary").IsRequired();
        entity.Property(l => l.Status).HasColumnName("status").IsRequired();
        entity.Property(l => l.CreatedAtUtc).HasColumnName("created_at_utc");

        PropertyBuilder<IReadOnlyList<string>> keyPrefs = entity.Property(l => l.KeyPreferences)
            .HasColumnName("key_preferences")
            .HasConversion(StringListConverter(), StringListComparer());
        PropertyBuilder<IReadOnlyList<LeadChatMessage>> transcript = entity.Property(l => l.ChatTranscript)
            .HasColumnName("chat_transcript")
            .HasConversion(ChatMessageListConverter(), ChatMessageListComparer());

        if (isNpgsql)
        {
            keyPrefs.HasColumnType("jsonb");
            transcript.HasColumnType("jsonb");
        }

        entity.HasOne(l => l.Property)
            .WithMany()
            .HasForeignKey(l => l.PropertyId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasIndex(l => l.PropertyId);
        entity.HasIndex(l => l.CreatedAtUtc);
    }

    private static ValueConverter<IReadOnlyList<LeadChatMessage>, string> ChatMessageListConverter() =>
        new(
            list => JsonSerializer.Serialize(list, _jsonOptions),
            json => string.IsNullOrWhiteSpace(json)
                ? Array.Empty<LeadChatMessage>()
                : JsonSerializer.Deserialize<LeadChatMessage[]>(json, _jsonOptions) ?? Array.Empty<LeadChatMessage>());

    private static ValueComparer<IReadOnlyList<LeadChatMessage>> ChatMessageListComparer() =>
        new(
            (left, right) => (left ?? Array.Empty<LeadChatMessage>()).SequenceEqual(right ?? Array.Empty<LeadChatMessage>()),
            list => list.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.GetHashCode())),
            list => list.ToArray());
}
