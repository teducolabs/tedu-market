using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeduMarket.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class CreateLastApprovedVersions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "last_approved_versions",
            columns: table => new
            {
                course_id = table.Column<Guid>(type: "uuid", nullable: false),
                snapshot = table.Column<string>(type: "jsonb", nullable: false),
                approved_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_last_approved_versions", x => x.course_id);
                table.ForeignKey(
                    name: "fk_last_approved_versions_courses_course_id",
                    column: x => x.course_id,
                    principalTable: "courses",
                    principalColumn: "course_id",
                    onDelete: ReferentialAction.Cascade);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "last_approved_versions");
    }
}
