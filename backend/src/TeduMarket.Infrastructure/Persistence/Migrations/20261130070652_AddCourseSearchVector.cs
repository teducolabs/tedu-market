using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeduMarket.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class AddCourseSearchVector : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Tìm kiếm full-text (T32, FR-44). EF Core không mô hình hóa extension, hàm và cột sinh tsvector nên viết SQL thô.
        migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS unaccent;");

        // unaccent() chỉ STABLE nên không dùng được trong cột sinh hay index; bọc lại với từ điển cố định để khai báo IMMUTABLE.
        migrationBuilder.Sql("""
            CREATE FUNCTION f_unaccent(input text) RETURNS text
            LANGUAGE sql IMMUTABLE PARALLEL SAFE STRICT
            RETURN public.unaccent('public.unaccent'::regdictionary, input);
            """);

        // Văn bản tìm kiếm của một Bản đã duyệt gần nhất: tiêu đề, mô tả và tiêu đề các bài học (nội dung khóa).
        migrationBuilder.Sql("""
            CREATE FUNCTION course_search_text(snapshot jsonb) RETURNS text
            LANGUAGE sql IMMUTABLE PARALLEL SAFE STRICT
            RETURN concat_ws(
                ' ',
                snapshot->>'title',
                snapshot->>'description',
                (SELECT string_agg(lesson->>'lessonTitle', ' ') FROM jsonb_array_elements(snapshot->'lessons') AS lesson));
            """);

        migrationBuilder.Sql("""
            ALTER TABLE last_approved_versions
            ADD COLUMN search_vector tsvector
            GENERATED ALWAYS AS (to_tsvector('simple', f_unaccent(course_search_text(snapshot)))) STORED;
            """);

        migrationBuilder.Sql("CREATE INDEX ix_last_approved_versions_search_vector ON last_approved_versions USING GIN (search_vector);");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP INDEX ix_last_approved_versions_search_vector;");
        migrationBuilder.Sql("ALTER TABLE last_approved_versions DROP COLUMN search_vector;");
        migrationBuilder.Sql("DROP FUNCTION course_search_text(jsonb);");
        migrationBuilder.Sql("DROP FUNCTION f_unaccent(text);");
        migrationBuilder.Sql("DROP EXTENSION unaccent;");
    }
}
