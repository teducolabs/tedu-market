using Dapper;
using Npgsql;
using TeduMarket.Application.Cart;
using TeduMarket.Application.Course;

namespace TeduMarket.Infrastructure.Cart;

internal sealed class CartDapperReader(NpgsqlDataSource dataSource, IThumbnailStorage thumbnailStorage) : ICartReader
{
    // Nội dung và Giá lấy từ Bản đã duyệt gần nhất (snapshot) như Danh sách khóa học, để Giá trong giỏ khớp Giá khách thấy.
    private const string _listSql = """
        SELECT i.course_id AS CourseId,
               v.snapshot->>'title' AS Title,
               v.snapshot->>'slug' AS Slug,
               (v.snapshot->>'price')::numeric AS Price,
               v.snapshot->>'thumbnailKey' AS ThumbnailKey,
               p.display_name AS InstructorDisplayName
        FROM carts c
        JOIN cart_items i ON i.cart_id = c.cart_id
        JOIN last_approved_versions v ON v.course_id = i.course_id
        LEFT JOIN instructor_profiles p ON p.instructor_profile_id = (v.snapshot->>'instructorProfileId')::uuid
        WHERE c.student_id = @StudentId
        ORDER BY i.added_at DESC, i.course_id DESC
        """;

    private const string _publishedSql = "SELECT EXISTS (SELECT 1 FROM courses WHERE course_id = @CourseId AND status = 'Published')";

    public async Task<IReadOnlyList<CartItemDto>> ListItemsAsync(Guid studentId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<Row>(
            new CommandDefinition(_listSql, new { StudentId = studentId }, cancellationToken: cancellationToken));
        return
        [
            .. rows.Select(row => new CartItemDto(
                row.CourseId,
                row.Title,
                row.Slug,
                row.Price,
                row.ThumbnailKey is null ? null : thumbnailStorage.GetPublicUrl(row.ThumbnailKey),
                row.InstructorDisplayName)),
        ];
    }

    public async Task<bool> IsPublishedAsync(Guid courseId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<bool>(
            new CommandDefinition(_publishedSql, new { CourseId = courseId }, cancellationToken: cancellationToken));
    }

    private sealed class Row
    {
        public Guid CourseId { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Slug { get; set; } = string.Empty;

        public decimal Price { get; set; }

        public string? ThumbnailKey { get; set; }

        public string? InstructorDisplayName { get; set; }
    }
}
