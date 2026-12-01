using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeduMarket.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class CreateCoupons : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "coupons",
            columns: table => new
            {
                coupon_id = table.Column<Guid>(type: "uuid", nullable: false),
                code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                discount_percent = table.Column<int>(type: "integer", nullable: false),
                expires_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                applies_to_all_courses = table.Column<bool>(type: "boolean", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_coupons", x => x.coupon_id);
                table.CheckConstraint("ck_coupons_discount_percent", "discount_percent BETWEEN 1 AND 100");
            });

        migrationBuilder.CreateTable(
            name: "coupon_courses",
            columns: table => new
            {
                coupon_id = table.Column<Guid>(type: "uuid", nullable: false),
                course_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_coupon_courses", x => new { x.coupon_id, x.course_id });
                table.ForeignKey(
                    name: "fk_coupon_courses_coupons_coupon_id",
                    column: x => x.coupon_id,
                    principalTable: "coupons",
                    principalColumn: "coupon_id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_coupon_courses_courses_course_id",
                    column: x => x.course_id,
                    principalTable: "courses",
                    principalColumn: "course_id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_coupon_courses_course_id",
            table: "coupon_courses",
            column: "course_id");

        migrationBuilder.CreateIndex(
            name: "ux_coupons_code",
            table: "coupons",
            column: "code",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "coupon_courses");

        migrationBuilder.DropTable(
            name: "coupons");
    }
}
