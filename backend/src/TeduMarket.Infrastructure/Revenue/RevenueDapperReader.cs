using Dapper;
using Npgsql;
using TeduMarket.Application.Revenue;

namespace TeduMarket.Infrastructure.Revenue;

internal sealed class RevenueDapperReader(NpgsqlDataSource dataSource) : IRevenueReader
{
    // Đơn chưa lưu thời điểm Đã thanh toán; Khoản chia ghi cùng transaction với lúc Đơn sang Paid (T60) nên dùng created_at của nó làm mốc.
    private const string _sql = """
        SELECT p.instructor_profile_id AS InstructorProfileId, p.display_name AS InstructorDisplayName,
               COALESCE(r.revenue, 0) AS Revenue, COALESCE(r.order_count, 0) AS OrderCount, COALESCE(r.share_amount, 0) AS ShareAmount,
               COALESCE((SELECT SUM(s.amount) FROM revenue_shares s
                         WHERE s.instructor_profile_id = p.instructor_profile_id AND s.status = 'ApprovedShare'), 0)
             - COALESCE((SELECT SUM(o.amount) FROM payouts o WHERE o.instructor_profile_id = p.instructor_profile_id), 0) AS Balance
        FROM instructor_profiles p
        LEFT JOIN (
            SELECT s.instructor_profile_id, SUM(i.final_price) AS revenue, COUNT(DISTINCT s.order_id)::int AS order_count, SUM(s.amount) AS share_amount
            FROM revenue_shares s
            JOIN orders o ON o.order_id = s.order_id AND o.status = 'Paid'
            JOIN order_items i ON i.order_id = s.order_id AND i.course_id = s.course_id
            WHERE (@From::timestamptz IS NULL OR s.created_at >= @From::timestamptz)
              AND (@To::timestamptz IS NULL OR s.created_at < @To::timestamptz)
            GROUP BY s.instructor_profile_id
        ) r ON r.instructor_profile_id = p.instructor_profile_id
        WHERE (@UserId::uuid IS NULL OR p.user_id = @UserId::uuid)
        ORDER BY (p.display_name IS NULL), p.display_name, p.instructor_profile_id
        """;

    public async Task<IReadOnlyList<InstructorRevenueDto>> ListByInstructorAsync(
        DateTimeOffset? fromInclusive, DateTimeOffset? toExclusive, Guid? instructorUserId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<InstructorRevenueDto>(new CommandDefinition(
            _sql,
            new { From = fromInclusive?.UtcDateTime, To = toExclusive?.UtcDateTime, UserId = instructorUserId },
            cancellationToken: cancellationToken));
        return [.. rows];
    }
}
