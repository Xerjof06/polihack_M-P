using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CozyNest.Infrastructure.Persistence.Migrations;

[DbContext(typeof(CozyNestDbContext))]
[Migration("20261206083000_AddPropertyImageEmbeddings")]
public sealed class AddPropertyImageEmbeddings : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);

        migrationBuilder.CreateTable(
            name: "property_image_embeddings",
            columns: table => new
            {
                id = table.Column<string>(type: "text", nullable: false),
                property_id = table.Column<string>(type: "text", nullable: false),
                image_url = table.Column<string>(type: "text", nullable: false),
                room_type = table.Column<string>(type: "text", nullable: false),
                visual_profile = table.Column<string>(type: "text", nullable: false),
                image_sha256 = table.Column<string>(type: "text", nullable: false),
                embedding = table.Column<string>(type: "jsonb", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_property_image_embeddings", x => x.id);
                table.ForeignKey(
                    name: "FK_property_image_embeddings_properties_property_id",
                    column: x => x.property_id,
                    principalTable: "properties",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_property_image_embeddings_property_id",
            table: "property_image_embeddings",
            column: "property_id");

        migrationBuilder.CreateIndex(
            name: "IX_property_image_embeddings_image_sha256",
            table: "property_image_embeddings",
            column: "image_sha256");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);

        migrationBuilder.DropTable(name: "property_image_embeddings");
    }
}

