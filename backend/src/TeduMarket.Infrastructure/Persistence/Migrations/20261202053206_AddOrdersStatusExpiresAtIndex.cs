using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeduMarket.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class AddOrdersStatusExpiresAtIndex : Migration
{
    private static readonly string[] _statusExpiresAtColumns = ["status", "expires_at"];

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "ix_orders_status_expires_at",
            table: "orders",
            columns: _statusExpiresAtColumns);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_orders_status_expires_at",
            table: "orders");
    }
}
