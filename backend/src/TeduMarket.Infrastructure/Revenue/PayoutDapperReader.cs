using Dapper;
using Npgsql;
using TeduMarket.Application.Common.Paging;
using TeduMarket.Application.Revenue;

namespace TeduMarket.Infrastructure.Revenue;

internal sealed class PayoutDapperReader(NpgsqlDataSource dataSource) : IPayoutReader
{
    private const string _countSql = "SELECT COUNT(*) FROM payouts";

    private const string _listSql = """
        SELECT o.payout_id AS PayoutId, o.instructor_profile_id AS InstructorProfileId, p.display_name AS InstructorDisplayName,
               o.amount AS Amount, o.created_by_user_id AS CreatedByUserId, o.created_at AS CreatedAt
        FROM payouts o
        JOIN instructor_profiles p ON p.instructor_profile_id = o.instructor_profile_id
        ORDER BY o.created_at DESC, o.payout_id DESC
        LIMIT @PageSize OFFSET @Offset
        """;

    public async Task<PagedResult<PayoutDto>> ListAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var totalCount = await connection.ExecuteScalarAsync<int>(new CommandDefinition(_countSql, cancellationToken: cancellationToken));
        var rows = await connection.QueryAsync<Row>(new CommandDefinition(
            _listSql, new { PageSize = pageSize, Offset = (pageNumber - 1) * pageSize }, cancellationToken: cancellationToken));
        return new PagedResult<PayoutDto>([.. rows.Select(ToDto)], pageNumber, pageSize, totalCount);
    }

    private static PayoutDto ToDto(Row row) => new(
        row.PayoutId, row.InstructorProfileId, row.InstructorDisplayName, row.Amount, row.CreatedByUserId,
        new DateTimeOffset(row.CreatedAt, TimeSpan.Zero));

    private sealed record Row(
        Guid PayoutId, Guid InstructorProfileId, string? InstructorDisplayName, decimal Amount, Guid CreatedByUserId, DateTime CreatedAt);
}
