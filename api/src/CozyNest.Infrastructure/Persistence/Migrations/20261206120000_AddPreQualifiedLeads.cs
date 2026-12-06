using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CozyNest.Infrastructure.Persistence.Migrations;

[DbContext(typeof(CozyNestDbContext))]
[Migration("20261206120000_AddPreQualifiedLeads")]
public sealed class AddPreQualifiedLeads : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);

        migrationBuilder.CreateTable(
            name: "leads",
            columns: table => new
            {
                id = table.Column<string>(type: "text", nullable: false),
                property_id = table.Column<string>(type: "text", nullable: false),
                client_name = table.Column<string>(type: "text", nullable: false),
                client_phone = table.Column<string>(type: "text", nullable: true),
                client_email = table.Column<string>(type: "text", nullable: true),
                preferred_move_in = table.Column<string>(type: "text", nullable: true),
                client_note = table.Column<string>(type: "text", nullable: true),
                budget_max_eur = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                desired_rooms = table.Column<int>(type: "integer", nullable: true),
                key_preferences = table.Column<string>(type: "jsonb", nullable: false),
                readiness_label = table.Column<string>(type: "text", nullable: false),
                match_score = table.Column<int>(type: "integer", nullable: false),
                ai_summary = table.Column<string>(type: "text", nullable: false),
                chat_transcript = table.Column<string>(type: "jsonb", nullable: false),
                status = table.Column<string>(type: "text", nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_leads", x => x.id);
                table.ForeignKey(
                    name: "FK_leads_properties_property_id",
                    column: x => x.property_id,
                    principalTable: "properties",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_leads_property_id",
            table: "leads",
            column: "property_id");

        migrationBuilder.CreateIndex(
            name: "IX_leads_created_at_utc",
            table: "leads",
            column: "created_at_utc");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);

        migrationBuilder.DropTable(name: "leads");
    }
}
