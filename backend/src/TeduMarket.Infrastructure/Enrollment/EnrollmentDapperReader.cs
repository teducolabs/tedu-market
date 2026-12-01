using Dapper;
using Npgsql;
using TeduMarket.Application.Course;
using TeduMarket.Application.Enrollment;

namespace TeduMarket.Infrastructure.Enrollment;

internal sealed class EnrollmentDapperReader(NpgsqlDataSource dataSource, IThumbnailStorage thumbnailStorage) : IEnrollmentReader
{
    private const string _existsSql =
        "SELECT EXISTS (SELECT 1 FROM enrollments WHERE student_id = @StudentId AND course_id = @CourseId)";

    private const string _anyForCourseSql = "SELECT EXISTS (SELECT 1 FROM enrollments WHERE course_id = @CourseId)";

    // Nội dung hiển thị lấy từ Bản đã duyệt gần nhất (snapshot) để khóa chờ duyệt lại hoặc bị từ chối vẫn hiện đúng bản đã mua.
    private const string _listSql = """
        SELECT e.course_id AS CourseId,
               v.snapshot->>'title' AS Title,
               v.snapshot->>'slug' AS Slug,
               v.snapshot->>'thumbnailKey' AS ThumbnailKey,
               p.display_name AS InstructorDisplayName,
               e.enrolled_at AS EnrolledAt
        FROM enrollments e
        JOIN last_approved_versions v ON v.course_id = e.course_id
        LEFT JOIN instructor_profiles p ON p.instructor_profile_id = (v.snapshot->>'instructorProfileId')::uuid
        WHERE e.student_id = @StudentId
        ORDER BY e.enrolled_at DESC, e.enrollment_id DESC
        """;

    public async Task<bool> ExistsAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<bool>(
            new CommandDefinition(_existsSql, new { StudentId = studentId, CourseId = courseId }, cancellationToken: cancellationToken));
    }

    public async Task<bool> HasAnyForCourseAsync(Guid courseId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<bool>(
            new CommandDefinition(_anyForCourseSql, new { CourseId = courseId }, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<MyCourseDto>> ListMyCoursesAsync(Guid studentId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<Row>(
            new CommandDefinition(_listSql, new { StudentId = studentId }, cancellationToken: cancellationToken));
        return rows
            .Select(row => new MyCourseDto(
                row.CourseId,
                row.Title,
                row.Slug,
                row.ThumbnailKey is null ? null : thumbnailStorage.GetPublicUrl(row.ThumbnailKey),
                row.InstructorDisplayName,
                row.EnrolledAt))
            .ToList();
    }

    private sealed class Row
    {
        public Guid CourseId { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Slug { get; set; } = string.Empty;

        public string? ThumbnailKey { get; set; }

        public string? InstructorDisplayName { get; set; }

        public DateTimeOffset EnrolledAt { get; set; }
    }
}
