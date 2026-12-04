using Dapper;
using Npgsql;
using TeduMarket.Application.Common.Paging;
using TeduMarket.Application.Revenue;

namespace TeduMarket.Infrastructure.Revenue;

internal sealed class RevenueShareDapperReader(NpgsqlDataSource dataSource) : IRevenueShareReader
{
    private const string _countPendingSql = "SELECT COUNT(*) FROM revenue_shares WHERE status = 'PendingShare'";

    private const string _listPendingSql = """
        SELECT s.revenue_share_id AS RevenueShareId, o.order_code AS OrderCode, s.course_id AS CourseId, c.title AS CourseTitle,
               s.instructor_profile_id AS InstructorProfileId, p.display_name AS InstructorDisplayName,
               s.amount AS Amount, s.share_rate AS ShareRate, s.created_at AS CreatedAt
        FROM revenue_shares s
        JOIN orders o ON o.order_id = s.order_id
        JOIN courses c ON c.course_id = s.course_id
        JOIN instructor_profiles p ON p.instructor_profile_id = s.instructor_profile_id
        WHERE s.status = 'PendingShare'
        ORDER BY s.created_at, s.revenue_share_id
        LIMIT @PageSize OFFSET @Offset
        """;

    private const string _balanceSql = """
        SELECT COALESCE(SUM(amount), 0) FROM revenue_shares
        WHERE instructor_profile_id = @InstructorProfileId AND status = 'ApprovedShare'
        """;

    public async Task<PagedResult<PendingShareDto>> ListPendingAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var totalCount = await connection.ExecuteScalarAsync<int>(new CommandDefinition(_countPendingSql, cancellationToken: cancellationToken));
        var rows = await connection.QueryAsync<Row>(new CommandDefinition(
            _listPendingSql, new { PageSize = pageSize, Offset = (pageNumber - 1) * pageSize }, cancellationToken: cancellationToken));
        return new PagedResult<PendingShareDto>([.. rows.Select(ToDto)], pageNumber, pageSize, totalCount);
    }

    public async Task<decimal> GetBalanceAsync(Guid instructorProfileId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<decimal>(
            new CommandDefinition(_balanceSql, new { InstructorProfileId = instructorProfileId }, cancellationToken: cancellationToken));
    }

    private static PendingShareDto ToDto(Row row) => new(
        row.RevenueShareId, row.OrderCode, row.CourseId, row.CourseTitle, row.InstructorProfileId, row.InstructorDisplayName,
        row.Amount, row.ShareRate, new DateTimeOffset(row.CreatedAt, TimeSpan.Zero));

    private sealed record Row(
        Guid RevenueShareId, string OrderCode, Guid CourseId, string CourseTitle, Guid InstructorProfileId,
        string? InstructorDisplayName, decimal Amount, int ShareRate, DateTime CreatedAt);
}
