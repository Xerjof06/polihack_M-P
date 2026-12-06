using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace CozyNest.Infrastructure.Persistence.Migrations;

[DbContext(typeof(CozyNestDbContext))]
internal sealed class CozyNestDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.HasAnnotation("ProductVersion", "10.0.1");

        modelBuilder.Entity("CozyNest.Domain.RealEstate.Neighborhood", b =>
        {
            b.Property<string>("Id").HasColumnType("text").HasColumnName("id");
            b.Property<decimal>("AvgBuyPerSqm").HasPrecision(10, 2).HasColumnType("numeric(10,2)").HasColumnName("avg_buy_per_sqm");
            b.Property<decimal>("AvgRentPerSqm").HasPrecision(10, 2).HasColumnType("numeric(10,2)").HasColumnName("avg_rent_per_sqm");
            b.Property<string>("City").IsRequired().HasColumnType("text").HasColumnName("city");
            b.Property<int>("DevelopmentPotentialScore").HasColumnType("integer").HasColumnName("development_potential_score");
            b.Property<string>("Name").IsRequired().HasColumnType("text").HasColumnName("name");
            b.Property<int>("QuietnessScore").HasColumnType("integer").HasColumnName("quietness_score");
            b.Property<int>("TransitScore").HasColumnType("integer").HasColumnName("transit_score");
            b.Property<string>("UpcomingProjects").IsRequired().HasColumnType("jsonb").HasColumnName("upcoming_projects");
            b.HasKey("Id");
            b.ToTable("neighborhoods", (string?)null);
        });

        modelBuilder.Entity("CozyNest.Domain.RealEstate.PropertyListing", b =>
        {
            b.Property<string>("Id").HasColumnType("text").HasColumnName("id");
            b.Property<string>("Address").IsRequired().HasColumnType("text").HasColumnName("address");
            b.Property<int>("BuildYear").HasColumnType("integer").HasColumnName("build_year");
            b.Property<int>("CozyScore").HasColumnType("integer").HasColumnName("cozy_score");
            b.Property<string>("Description").IsRequired().HasColumnType("text").HasColumnName("description");
            b.Property<int>("Floor").HasColumnType("integer").HasColumnName("floor");
            b.Property<bool>("HasElevator").HasColumnType("boolean").HasColumnName("has_elevator");
            b.Property<string>("HeatingType").IsRequired().HasColumnType("text").HasColumnName("heating_type");
            b.Property<string>("Images").IsRequired().HasColumnType("jsonb").HasColumnName("images");
            b.Property<bool>("Insulated").HasColumnType("boolean").HasColumnName("insulated");
            b.Property<double>("Lat").HasColumnType("double precision").HasColumnName("lat");
            b.Property<double>("Lng").HasColumnType("double precision").HasColumnName("lng");
            b.Property<string>("Mode").IsRequired().HasColumnType("text").HasColumnName("mode");
            b.Property<int>("NaturalLightScore").HasColumnType("integer").HasColumnName("natural_light_score");
            b.Property<string>("NeighborhoodId").IsRequired().HasColumnType("text").HasColumnName("neighborhood_id");
            b.Property<string>("OwnerContact").IsRequired().HasColumnType("text").HasColumnName("owner_contact");
            b.Property<bool>("PetFriendly").HasColumnType("boolean").HasColumnName("pet_friendly");
            b.Property<decimal>("Price").HasPrecision(12, 2).HasColumnType("numeric(12,2)").HasColumnName("price");
            b.Property<string>("RedFlags").IsRequired().HasColumnType("jsonb").HasColumnName("red_flags");
            b.Property<int>("Rooms").HasColumnType("integer").HasColumnName("rooms");
            b.Property<int>("Sqm").HasColumnType("integer").HasColumnName("sqm");
            b.Property<string>("Title").IsRequired().HasColumnType("text").HasColumnName("title");
            b.Property<int>("TotalFloors").HasColumnType("integer").HasColumnName("total_floors");
            b.Property<string>("VibeTags").IsRequired().HasColumnType("jsonb").HasColumnName("vibe_tags");
            b.Property<bool>("WorkFromHomeReady").HasColumnType("boolean").HasColumnName("work_from_home_ready");
            b.HasKey("Id");
            b.HasIndex("NeighborhoodId");
            b.ToTable("properties", (string?)null);
        });

        modelBuilder.Entity("CozyNest.Domain.RealEstate.PropertyImageEmbedding", b =>
        {
            b.Property<string>("Id").HasColumnType("text").HasColumnName("id");
            b.Property<string>("Embedding").IsRequired().HasColumnType("jsonb").HasColumnName("embedding");
            b.Property<string>("ImageSha256").IsRequired().HasColumnType("text").HasColumnName("image_sha256");
            b.Property<string>("ImageUrl").IsRequired().HasColumnType("text").HasColumnName("image_url");
            b.Property<string>("PropertyId").IsRequired().HasColumnType("text").HasColumnName("property_id");
            b.Property<string>("RoomType").IsRequired().HasColumnType("text").HasColumnName("room_type");
            b.Property<string>("VisualProfile").IsRequired().HasColumnType("text").HasColumnName("visual_profile");
            b.HasKey("Id");
            b.HasIndex("ImageSha256");
            b.HasIndex("PropertyId");
            b.ToTable("property_image_embeddings", (string?)null);
        });

        modelBuilder.Entity("CozyNest.Domain.RealEstate.PropertyListing", b =>
        {
            b.HasOne("CozyNest.Domain.RealEstate.Neighborhood", "Neighborhood")
                .WithMany()
                .HasForeignKey("NeighborhoodId")
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
            b.Navigation("Neighborhood");
        });

        modelBuilder.Entity("CozyNest.Domain.Leads.PreQualifiedLead", b =>
        {
            b.Property<string>("Id").HasColumnType("text").HasColumnName("id");
            b.Property<string>("AiSummary").IsRequired().HasColumnType("text").HasColumnName("ai_summary");
            b.Property<decimal?>("BudgetMaxEur").HasPrecision(12, 2).HasColumnType("numeric(12,2)").HasColumnName("budget_max_eur");
            b.Property<string>("ChatTranscript").IsRequired().HasColumnType("jsonb").HasColumnName("chat_transcript");
            b.Property<string>("ClientEmail").HasColumnType("text").HasColumnName("client_email");
            b.Property<string>("ClientName").IsRequired().HasColumnType("text").HasColumnName("client_name");
            b.Property<string>("ClientNote").HasColumnType("text").HasColumnName("client_note");
            b.Property<string>("ClientPhone").HasColumnType("text").HasColumnName("client_phone");
            b.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("timestamp with time zone").HasColumnName("created_at_utc");
            b.Property<int?>("DesiredRooms").HasColumnType("integer").HasColumnName("desired_rooms");
            b.Property<string>("KeyPreferences").IsRequired().HasColumnType("jsonb").HasColumnName("key_preferences");
            b.Property<int>("MatchScore").HasColumnType("integer").HasColumnName("match_score");
            b.Property<string>("PreferredMoveIn").HasColumnType("text").HasColumnName("preferred_move_in");
            b.Property<string>("PropertyId").IsRequired().HasColumnType("text").HasColumnName("property_id");
            b.Property<string>("ReadinessLabel").IsRequired().HasColumnType("text").HasColumnName("readiness_label");
            b.Property<string>("Status").IsRequired().HasColumnType("text").HasColumnName("status");
            b.HasKey("Id");
            b.HasIndex("CreatedAtUtc");
            b.HasIndex("PropertyId");
            b.ToTable("leads", (string?)null);
        });

        modelBuilder.Entity("CozyNest.Domain.Leads.PreQualifiedLead", b =>
        {
            b.HasOne("CozyNest.Domain.RealEstate.PropertyListing", "Property")
                .WithMany()
                .HasForeignKey("PropertyId")
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
            b.Navigation("Property");
        });

        modelBuilder.Entity("CozyNest.Domain.RealEstate.PropertyImageEmbedding", b =>
        {
            b.HasOne("CozyNest.Domain.RealEstate.PropertyListing", "Property")
                .WithMany()
                .HasForeignKey("PropertyId")
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired();
            b.Navigation("Property");
        });
    }
}
