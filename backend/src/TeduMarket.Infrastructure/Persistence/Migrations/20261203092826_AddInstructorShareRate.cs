using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeduMarket.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class AddInstructorShareRate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "share_rate",
            table: "instructor_profiles",
            type: "integer",
            nullable: true);

        migrationBuilder.AddCheckConstraint(
            name: "ck_instructor_profiles_share_rate",
            table: "instructor_profiles",
            sql: "share_rate IS NULL OR (share_rate >= 0 AND share_rate <= 100)");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "ck_instructor_profiles_share_rate",
            table: "instructor_profiles");

        migrationBuilder.DropColumn(
            name: "share_rate",
            table: "instructor_profiles");
    }
}
