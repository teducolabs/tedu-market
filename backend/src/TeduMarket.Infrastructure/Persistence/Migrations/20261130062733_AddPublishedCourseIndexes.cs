using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeduMarket.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class AddPublishedCourseIndexes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "ix_courses_published_created_at",
            table: "courses",
            columns: ["created_at", "course_id"],
            descending: [],
            filter: "status = 'Published'");

        // Truy vấn công khai (T31) lọc và sắp xếp theo giá trị trong snapshot JSONB nên cần index trên biểu thức; EF Core không mô hình hóa được loại index này.
        migrationBuilder.Sql("CREATE INDEX ix_last_approved_versions_category_id ON last_approved_versions (((snapshot->>'categoryId')::uuid));");
        migrationBuilder.Sql("CREATE INDEX ix_last_approved_versions_price ON last_approved_versions (((snapshot->>'price')::numeric));");
        migrationBuilder.Sql("CREATE INDEX ix_last_approved_versions_slug ON last_approved_versions ((snapshot->>'slug'));");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP INDEX ix_last_approved_versions_slug;");
        migrationBuilder.Sql("DROP INDEX ix_last_approved_versions_price;");
        migrationBuilder.Sql("DROP INDEX ix_last_approved_versions_category_id;");
        migrationBuilder.DropIndex(
            name: "ix_courses_published_created_at",
            table: "courses");
    }
}
