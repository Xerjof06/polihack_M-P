using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CozyNest.Infrastructure.Persistence.Migrations;

[DbContext(typeof(CozyNestDbContext))]
[Migration("20261205120000_InitialCreate")]
public sealed class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);

        migrationBuilder.CreateTable(
            name: "neighborhoods",
            columns: table => new
            {
                id = table.Column<string>(type: "text", nullable: false),
                name = table.Column<string>(type: "text", nullable: false),
                city = table.Column<string>(type: "text", nullable: false),
                avg_rent_per_sqm = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                avg_buy_per_sqm = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                development_potential_score = table.Column<int>(type: "integer", nullable: false),
                quietness_score = table.Column<int>(type: "integer", nullable: false),
                transit_score = table.Column<int>(type: "integer", nullable: false),
                upcoming_projects = table.Column<string>(type: "jsonb", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_neighborhoods", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "properties",
            columns: table => new
            {
                id = table.Column<string>(type: "text", nullable: false),
                title = table.Column<string>(type: "text", nullable: false),
                mode = table.Column<string>(type: "text", nullable: false),
                price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                sqm = table.Column<int>(type: "integer", nullable: false),
                rooms = table.Column<int>(type: "integer", nullable: false),
                floor = table.Column<int>(type: "integer", nullable: false),
                total_floors = table.Column<int>(type: "integer", nullable: false),
                has_elevator = table.Column<bool>(type: "boolean", nullable: false),
                build_year = table.Column<int>(type: "integer", nullable: false),
                neighborhood_id = table.Column<string>(type: "text", nullable: false),
                address = table.Column<string>(type: "text", nullable: false),
                lat = table.Column<double>(type: "double precision", nullable: false),
                lng = table.Column<double>(type: "double precision", nullable: false),
                heating_type = table.Column<string>(type: "text", nullable: false),
                insulated = table.Column<bool>(type: "boolean", nullable: false),
                pet_friendly = table.Column<bool>(type: "boolean", nullable: false),
                work_from_home_ready = table.Column<bool>(type: "boolean", nullable: false),
                natural_light_score = table.Column<int>(type: "integer", nullable: false),
                cozy_score = table.Column<int>(type: "integer", nullable: false),
                vibe_tags = table.Column<string>(type: "jsonb", nullable: false),
                images = table.Column<string>(type: "jsonb", nullable: false),
                description = table.Column<string>(type: "text", nullable: false),
                red_flags = table.Column<string>(type: "jsonb", nullable: false),
                owner_contact = table.Column<string>(type: "text", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_properties", x => x.id);
                table.ForeignKey(
                    name: "FK_properties_neighborhoods_neighborhood_id",
                    column: x => x.neighborhood_id,
                    principalTable: "neighborhoods",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "viewing_requests",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                property_id = table.Column<string>(type: "text", nullable: false),
                user_id = table.Column<string>(type: "text", nullable: false),
                proposed_date_time = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                proposed_price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                message_to_owner = table.Column<string>(type: "text", nullable: false),
                status = table.Column<string>(type: "text", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_viewing_requests", x => x.id);
                table.ForeignKey(
                    name: "FK_viewing_requests_properties_property_id",
                    column: x => x.property_id,
                    principalTable: "properties",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_properties_neighborhood_id",
            table: "properties",
            column: "neighborhood_id");

        migrationBuilder.CreateIndex(
            name: "IX_viewing_requests_property_id",
            table: "viewing_requests",
            column: "property_id");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);

        migrationBuilder.DropTable(name: "viewing_requests");
        migrationBuilder.DropTable(name: "properties");
        migrationBuilder.DropTable(name: "neighborhoods");
    }
}
