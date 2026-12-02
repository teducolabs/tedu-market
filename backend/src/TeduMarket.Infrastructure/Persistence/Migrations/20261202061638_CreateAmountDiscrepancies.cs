using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeduMarket.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class CreateAmountDiscrepancies : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "amount_discrepancies",
            columns: table => new
            {
                amount_discrepancy_id = table.Column<Guid>(type: "uuid", nullable: false),
                order_id = table.Column<Guid>(type: "uuid", nullable: false),
                payment_id = table.Column<Guid>(type: "uuid", nullable: false),
                expected_amount = table.Column<decimal>(type: "numeric(18,0)", nullable: false),
                received_amount = table.Column<decimal>(type: "numeric(18,0)", nullable: false),
                amount = table.Column<decimal>(type: "numeric(18,0)", nullable: false),
                recorded_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_amount_discrepancies", x => x.amount_discrepancy_id);
                table.ForeignKey(
                    name: "fk_amount_discrepancies_orders_order_id",
                    column: x => x.order_id,
                    principalTable: "orders",
                    principalColumn: "order_id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_amount_discrepancies_payments_payment_id",
                    column: x => x.payment_id,
                    principalTable: "payments",
                    principalColumn: "payment_id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_amount_discrepancies_order_id",
            table: "amount_discrepancies",
            column: "order_id");

        migrationBuilder.CreateIndex(
            name: "ux_amount_discrepancies_payment_id",
            table: "amount_discrepancies",
            column: "payment_id",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "amount_discrepancies");
    }
}
