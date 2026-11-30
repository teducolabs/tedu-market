using Dapper;
using Npgsql;
using TeduMarket.Application.Course;

namespace TeduMarket.Infrastructure.Course;

internal sealed class CourseRejectionDapperReader(NpgsqlDataSource dataSource) : ICourseRejectionReader
{
    private const string _listSql = """
        SELECT r.course_rejection_id AS CourseRejectionId,
               r.course_id AS CourseId,
               r.rejection_reason AS RejectionReason,
               r.rejected_by_user_id AS RejectedByUserId,
               r.rejected_at AS RejectedAt
        FROM course_rejections r
        WHERE r.course_id = @CourseId
        ORDER BY r.rejected_at DESC, r.course_rejection_id DESC
        """;

    public async Task<IReadOnlyList<CourseRejectionDto>> ListByCourseAsync(Guid courseId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<Row>(
            new CommandDefinition(_listSql, new { CourseId = courseId }, cancellationToken: cancellationToken));
        return [.. rows.Select(row => new CourseRejectionDto(row.CourseRejectionId, row.CourseId, row.RejectionReason, row.RejectedByUserId, row.RejectedAt))];
    }

    private sealed class Row
    {
        public Guid CourseRejectionId { get; set; }

        public Guid CourseId { get; set; }

        public string RejectionReason { get; set; } = string.Empty;

        public Guid RejectedByUserId { get; set; }

        public DateTimeOffset RejectedAt { get; set; }
    }
}
