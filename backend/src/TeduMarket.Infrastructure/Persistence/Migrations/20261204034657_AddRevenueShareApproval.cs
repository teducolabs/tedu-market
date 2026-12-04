using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeduMarket.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class AddRevenueShareApproval : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "approved_at",
            table: "revenue_shares",
            type: "timestamptz",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "approved_by_user_id",
            table: "revenue_shares",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_revenue_shares_approved_by_user_id",
            table: "revenue_shares",
            column: "approved_by_user_id");

        migrationBuilder.AddForeignKey(
            name: "fk_revenue_shares_users_approved_by_user_id",
            table: "revenue_shares",
            column: "approved_by_user_id",
            principalTable: "users",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "fk_revenue_shares_users_approved_by_user_id",
            table: "revenue_shares");

        migrationBuilder.DropIndex(
            name: "IX_revenue_shares_approved_by_user_id",
            table: "revenue_shares");

        migrationBuilder.DropColumn(
            name: "approved_at",
            table: "revenue_shares");

        migrationBuilder.DropColumn(
            name: "approved_by_user_id",
            table: "revenue_shares");
    }
}
