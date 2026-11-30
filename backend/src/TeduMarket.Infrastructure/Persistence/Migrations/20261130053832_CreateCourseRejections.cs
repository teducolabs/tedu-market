using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeduMarket.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class CreateCourseRejections : Migration
{
    private static readonly string[] _rejectionIndexColumns = ["course_id", "rejected_at"];

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "course_rejections",
            columns: table => new
            {
                course_rejection_id = table.Column<Guid>(type: "uuid", nullable: false),
                course_id = table.Column<Guid>(type: "uuid", nullable: false),
                rejection_reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                rejected_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                rejected_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_course_rejections", x => x.course_rejection_id);
                table.ForeignKey(
                    name: "fk_course_rejections_courses_course_id",
                    column: x => x.course_id,
                    principalTable: "courses",
                    principalColumn: "course_id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_course_rejections_course_id_rejected_at",
            table: "course_rejections",
            columns: _rejectionIndexColumns);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "course_rejections");
    }
}
