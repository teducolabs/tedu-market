using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeduMarket.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class CreatePayouts : Migration
{
    private static readonly string[] _instructorProfileCreatedAtColumns = ["instructor_profile_id", "created_at"];

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "payouts",
            columns: table => new
            {
                payout_id = table.Column<Guid>(type: "uuid", nullable: false),
                instructor_profile_id = table.Column<Guid>(type: "uuid", nullable: false),
                amount = table.Column<decimal>(type: "numeric(18,0)", nullable: false),
                created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_payouts", x => x.payout_id);
                table.CheckConstraint("ck_payouts_amount", "amount > 0");
                table.ForeignKey(
                    name: "fk_payouts_instructor_profiles_instructor_profile_id",
                    column: x => x.instructor_profile_id,
                    principalTable: "instructor_profiles",
                    principalColumn: "instructor_profile_id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_payouts_users_created_by_user_id",
                    column: x => x.created_by_user_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_payouts_created_by_user_id",
            table: "payouts",
            column: "created_by_user_id");

        migrationBuilder.CreateIndex(
            name: "ix_payouts_instructor_profile_id_created_at",
            table: "payouts",
            columns: _instructorProfileCreatedAtColumns);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "payouts");
    }
}
