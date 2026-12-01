using Dapper;
using Npgsql;
using TeduMarket.Application.Course;

namespace TeduMarket.Infrastructure.Course;

internal sealed class LessonDapperReader(NpgsqlDataSource dataSource) : ILessonReader
{
    private const string _listSql = """
        SELECT l.lesson_id AS LessonId,
               l.course_id AS CourseId,
               l.lesson_title AS LessonTitle,
               l.lesson_order AS LessonOrder,
               l.is_preview AS IsPreview,
               v.video_processing_status AS VideoProcessingStatus
        FROM lessons l
        LEFT JOIN videos v ON v.lesson_id = l.lesson_id
        WHERE l.course_id = @CourseId
        ORDER BY l.lesson_order, l.created_at
        """;

    public async Task<IReadOnlyList<LessonListItemDto>> ListByCourseAsync(Guid courseId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<Row>(
            new CommandDefinition(_listSql, new { CourseId = courseId }, cancellationToken: cancellationToken));
        return [.. rows.Select(row => new LessonListItemDto(row.LessonId, row.CourseId, row.LessonTitle, row.LessonOrder, row.IsPreview, row.VideoProcessingStatus))];
    }

    private sealed class Row
    {
        public Guid LessonId { get; set; }

        public Guid CourseId { get; set; }

        public string LessonTitle { get; set; } = string.Empty;

        public int LessonOrder { get; set; }

        public bool IsPreview { get; set; }

        public string? VideoProcessingStatus { get; set; }
    }
}
