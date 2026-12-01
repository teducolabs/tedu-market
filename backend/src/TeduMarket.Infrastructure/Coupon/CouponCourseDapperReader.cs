using Dapper;
using Npgsql;
using TeduMarket.Application.Coupon;

namespace TeduMarket.Infrastructure.Coupon;

internal sealed class CouponCourseDapperReader(NpgsqlDataSource dataSource) : ICouponCourseReader
{
    private const string _existingSql = "SELECT course_id FROM courses WHERE course_id = ANY(@CourseIds)";

    public async Task<IReadOnlyList<Guid>> FindMissingCourseIdsAsync(IReadOnlyCollection<Guid> courseIds, CancellationToken cancellationToken)
    {
        if (courseIds.Count == 0)
        {
            return [];
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var existing = (await connection.QueryAsync<Guid>(
            new CommandDefinition(_existingSql, new { CourseIds = courseIds.ToArray() }, cancellationToken: cancellationToken))).ToHashSet();
        return [.. courseIds.Distinct().Where(courseId => !existing.Contains(courseId))];
    }
}
