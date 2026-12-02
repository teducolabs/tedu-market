using Dapper;
using Npgsql;
using TeduMarket.Application.Order;

namespace TeduMarket.Infrastructure.Order;

internal sealed class OrderDapperReader(NpgsqlDataSource dataSource) : IOrderReader
{
    private const string _anyForCourseSql = "SELECT EXISTS (SELECT 1 FROM order_items WHERE course_id = @CourseId)";

    public async Task<bool> HasAnyForCourseAsync(Guid courseId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<bool>(
            new CommandDefinition(_anyForCourseSql, new { CourseId = courseId }, cancellationToken: cancellationToken));
    }
}
