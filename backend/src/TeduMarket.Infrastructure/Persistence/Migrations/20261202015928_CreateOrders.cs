using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeduMarket.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class CreateOrders : Migration
{
    private static readonly string[] _studentIdempotencyKeyColumns = ["student_id", "idempotency_key"];

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "orders",
            columns: table => new
            {
                order_id = table.Column<Guid>(type: "uuid", nullable: false),
                order_code = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                student_id = table.Column<Guid>(type: "uuid", nullable: false),
                status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                coupon_code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                list_total = table.Column<decimal>(type: "numeric(18,0)", nullable: false),
                discount_amount = table.Column<decimal>(type: "numeric(18,0)", nullable: false),
                final_price = table.Column<decimal>(type: "numeric(18,0)", nullable: false),
                idempotency_key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                expires_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_orders", x => x.order_id);
                table.ForeignKey(
                    name: "fk_orders_users_student_id",
                    column: x => x.student_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "order_items",
            columns: table => new
            {
                order_id = table.Column<Guid>(type: "uuid", nullable: false),
                course_id = table.Column<Guid>(type: "uuid", nullable: false),
                price = table.Column<decimal>(type: "numeric(18,0)", nullable: false),
                final_price = table.Column<decimal>(type: "numeric(18,0)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_order_items", x => new { x.order_id, x.course_id });
                table.ForeignKey(
                    name: "fk_order_items_courses_course_id",
                    column: x => x.course_id,
                    principalTable: "courses",
                    principalColumn: "course_id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_order_items_orders_order_id",
                    column: x => x.order_id,
                    principalTable: "orders",
                    principalColumn: "order_id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_order_items_course_id",
            table: "order_items",
            column: "course_id");

        migrationBuilder.CreateIndex(
            name: "ux_orders_order_code",
            table: "orders",
            column: "order_code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ux_orders_student_id_idempotency_key",
            table: "orders",
            columns: _studentIdempotencyKeyColumns,
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "order_items");

        migrationBuilder.DropTable(
            name: "orders");
    }
}
