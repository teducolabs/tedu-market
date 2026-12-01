using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeduMarket.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class CreateEnrollments : Migration
{
    private static readonly string[] _studentCourseColumns = ["student_id", "course_id"];

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "enrollments",
            columns: table => new
            {
                enrollment_id = table.Column<Guid>(type: "uuid", nullable: false),
                student_id = table.Column<Guid>(type: "uuid", nullable: false),
                course_id = table.Column<Guid>(type: "uuid", nullable: false),
                enrolled_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_enrollments", x => x.enrollment_id);
                table.ForeignKey(
                    name: "fk_enrollments_courses_course_id",
                    column: x => x.course_id,
                    principalTable: "courses",
                    principalColumn: "course_id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_enrollments_users_student_id",
                    column: x => x.student_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_enrollments_course_id",
            table: "enrollments",
            column: "course_id");

        migrationBuilder.CreateIndex(
            name: "ux_enrollments_student_id_course_id",
            table: "enrollments",
            columns: _studentCourseColumns,
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "enrollments");
    }
}
