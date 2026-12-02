using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeduMarket.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class CreateOrderResolutions : Migration
{
    private static readonly string[] _resolutionIndexColumns = ["order_id", "resolved_at"];

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "order_resolutions",
            columns: table => new
            {
                order_resolution_id = table.Column<Guid>(type: "uuid", nullable: false),
                order_id = table.Column<Guid>(type: "uuid", nullable: false),
                resolved_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                previous_status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                resolved_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_order_resolutions", x => x.order_resolution_id);
                table.ForeignKey(
                    name: "fk_order_resolutions_orders_order_id",
                    column: x => x.order_id,
                    principalTable: "orders",
                    principalColumn: "order_id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_order_resolutions_users_resolved_by_user_id",
                    column: x => x.resolved_by_user_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_order_resolutions_order_id_resolved_at",
            table: "order_resolutions",
            columns: _resolutionIndexColumns);

        migrationBuilder.CreateIndex(
            name: "IX_order_resolutions_resolved_by_user_id",
            table: "order_resolutions",
            column: "resolved_by_user_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "order_resolutions");
    }
}
