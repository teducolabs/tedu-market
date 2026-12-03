using Dapper;
using Npgsql;
using TeduMarket.Application.Common.Paging;
using TeduMarket.Application.Video;

namespace TeduMarket.Infrastructure.Video;

internal sealed class VideoErrorReportDapperReader(NpgsqlDataSource dataSource) : IVideoErrorReportReader
{
    private const string _existsSql =
        "SELECT EXISTS (SELECT 1 FROM video_error_reports WHERE student_id = @StudentId AND lesson_id = @LessonId)";

    private const string _countSql = "SELECT COUNT(*) FROM video_error_reports";

    // Trạng thái Video lấy lúc xem (LEFT JOIN) để Admin thấy video đã được xử lý lại hay chưa.
    private const string _selectSql = """
        SELECT r.video_error_report_id AS VideoErrorReportId, r.lesson_id AS LessonId, l.lesson_title AS LessonTitle,
               l.course_id AS CourseId, c.title AS CourseTitle, r.student_id AS StudentId, u.email AS StudentEmail,
               v.video_processing_status AS VideoProcessingStatus, r.created_at AS CreatedAt
        FROM video_error_reports r
        JOIN lessons l ON l.lesson_id = r.lesson_id
        JOIN courses c ON c.course_id = l.course_id
        LEFT JOIN users u ON u.id = r.student_id
        LEFT JOIN videos v ON v.lesson_id = r.lesson_id
        """;

    private const string _findSql = _selectSql + " WHERE r.student_id = @StudentId AND r.lesson_id = @LessonId";

    private const string _listSql = _selectSql + " ORDER BY r.created_at DESC, r.video_error_report_id LIMIT @PageSize OFFSET @Offset";

    public async Task<bool> ExistsAsync(Guid studentId, Guid lessonId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<bool>(
            new CommandDefinition(_existsSql, new { StudentId = studentId, LessonId = lessonId }, cancellationToken: cancellationToken));
    }

    public async Task<VideoErrorReportDto?> FindAsync(Guid studentId, Guid lessonId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<Row>(
            new CommandDefinition(_findSql, new { StudentId = studentId, LessonId = lessonId }, cancellationToken: cancellationToken));
        return row is null ? null : ToDto(row);
    }

    public async Task<PagedResult<VideoErrorReportDto>> ListAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var totalCount = await connection.ExecuteScalarAsync<int>(new CommandDefinition(_countSql, cancellationToken: cancellationToken));
        var rows = await connection.QueryAsync<Row>(new CommandDefinition(
            _listSql, new { PageSize = pageSize, Offset = (pageNumber - 1) * pageSize }, cancellationToken: cancellationToken));
        return new PagedResult<VideoErrorReportDto>([.. rows.Select(ToDto)], pageNumber, pageSize, totalCount);
    }

    private static VideoErrorReportDto ToDto(Row row) => new(
        row.VideoErrorReportId, row.LessonId, row.LessonTitle, row.CourseId, row.CourseTitle, row.StudentId, row.StudentEmail,
        row.VideoProcessingStatus ?? string.Empty, new DateTimeOffset(row.CreatedAt, TimeSpan.Zero));

    private sealed record Row(
        Guid VideoErrorReportId, Guid LessonId, string LessonTitle, Guid CourseId, string CourseTitle,
        Guid StudentId, string? StudentEmail, string? VideoProcessingStatus, DateTime CreatedAt);
}
