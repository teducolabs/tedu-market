using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeduMarket.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class CreateRevenueSharesAndOrderItemShareRate : Migration
{
    private static readonly string[] _profileStatusColumns = ["instructor_profile_id", "status"];
    private static readonly string[] _orderCourseColumns = ["order_id", "course_id"];

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "share_rate",
            table: "order_items",
            type: "integer",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "revenue_shares",
            columns: table => new
            {
                revenue_share_id = table.Column<Guid>(type: "uuid", nullable: false),
                order_id = table.Column<Guid>(type: "uuid", nullable: false),
                course_id = table.Column<Guid>(type: "uuid", nullable: false),
                instructor_profile_id = table.Column<Guid>(type: "uuid", nullable: false),
                amount = table.Column<decimal>(type: "numeric(18,0)", nullable: false),
                share_rate = table.Column<int>(type: "integer", nullable: false),
                status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_revenue_shares", x => x.revenue_share_id);
                table.CheckConstraint("ck_revenue_shares_share_rate", "share_rate >= 0 AND share_rate <= 100");
                table.ForeignKey(
                    name: "fk_revenue_shares_courses_course_id",
                    column: x => x.course_id,
                    principalTable: "courses",
                    principalColumn: "course_id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_revenue_shares_instructor_profiles_instructor_profile_id",
                    column: x => x.instructor_profile_id,
                    principalTable: "instructor_profiles",
                    principalColumn: "instructor_profile_id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_revenue_shares_orders_order_id",
                    column: x => x.order_id,
                    principalTable: "orders",
                    principalColumn: "order_id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.AddCheckConstraint(
            name: "ck_order_items_share_rate",
            table: "order_items",
            sql: "share_rate IS NULL OR (share_rate >= 0 AND share_rate <= 100)");

        migrationBuilder.CreateIndex(
            name: "IX_revenue_shares_course_id",
            table: "revenue_shares",
            column: "course_id");

        migrationBuilder.CreateIndex(
            name: "ix_revenue_shares_instructor_profile_id_status",
            table: "revenue_shares",
            columns: _profileStatusColumns);

        migrationBuilder.CreateIndex(
            name: "ux_revenue_shares_order_id_course_id",
            table: "revenue_shares",
            columns: _orderCourseColumns,
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "revenue_shares");

        migrationBuilder.DropCheckConstraint(
            name: "ck_order_items_share_rate",
            table: "order_items");

        migrationBuilder.DropColumn(
            name: "share_rate",
            table: "order_items");
    }
}
