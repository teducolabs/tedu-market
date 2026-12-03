using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeduMarket.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class CreateVideoErrorReports : Migration
{
    private static readonly string[] _studentLessonIndexColumns = ["student_id", "lesson_id"];

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "video_error_reports",
            columns: table => new
            {
                video_error_report_id = table.Column<Guid>(type: "uuid", nullable: false),
                student_id = table.Column<Guid>(type: "uuid", nullable: false),
                lesson_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_video_error_reports", x => x.video_error_report_id);
                table.ForeignKey(
                    name: "fk_video_error_reports_lessons_lesson_id",
                    column: x => x.lesson_id,
                    principalTable: "lessons",
                    principalColumn: "lesson_id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_video_error_reports_users_student_id",
                    column: x => x.student_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_video_error_reports_lesson_id",
            table: "video_error_reports",
            column: "lesson_id");

        migrationBuilder.CreateIndex(
            name: "ux_video_error_reports_student_id_lesson_id",
            table: "video_error_reports",
            columns: _studentLessonIndexColumns,
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "video_error_reports");
    }
}
