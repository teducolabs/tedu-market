using Dapper;
using Npgsql;
using TeduMarket.Application.Coupon;

namespace TeduMarket.Infrastructure.Coupon;

internal sealed class CouponDapperReader(NpgsqlDataSource dataSource) : ICouponReader
{
    private const string _listSql = """
        SELECT c.coupon_id AS CouponId,
               c.code AS Code,
               c.discount_percent AS DiscountPercent,
               c.expires_at AS ExpiresAt,
               c.applies_to_all_courses AS AppliesToAllCourses,
               cc.course_id AS CourseId,
               course.title AS CourseTitle
        FROM coupons c
        LEFT JOIN coupon_courses cc ON cc.coupon_id = c.coupon_id
        LEFT JOIN courses course ON course.course_id = cc.course_id
        WHERE (@CouponId IS NULL OR c.coupon_id = @CouponId)
        ORDER BY c.created_at DESC, c.coupon_id, course.title, cc.course_id
        """;

    public async Task<IReadOnlyList<CouponDto>> ListAsync(CancellationToken cancellationToken) =>
        await QueryAsync(null, cancellationToken);

    public async Task<CouponDto?> FindAsync(Guid couponId, CancellationToken cancellationToken) =>
        (await QueryAsync(couponId, cancellationToken)).SingleOrDefault();

    private async Task<IReadOnlyList<CouponDto>> QueryAsync(Guid? couponId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<Row>(
            new CommandDefinition(_listSql, new { CouponId = couponId }, cancellationToken: cancellationToken));
        return
        [
            .. rows.GroupBy(row => row.CouponId).Select(group =>
            {
                var first = group.First();
                return new CouponDto(
                    first.CouponId,
                    first.Code,
                    first.DiscountPercent,
                    first.ExpiresAt,
                    first.AppliesToAllCourses,
                    [.. group.Where(row => row.CourseId is not null).Select(row => new CouponCourseDto(row.CourseId!.Value, row.CourseTitle ?? string.Empty))]);
            }),
        ];
    }

    private sealed class Row
    {
        public Guid CouponId { get; set; }

        public string Code { get; set; } = string.Empty;

        public int DiscountPercent { get; set; }

        public DateTimeOffset ExpiresAt { get; set; }

        public bool AppliesToAllCourses { get; set; }

        public Guid? CourseId { get; set; }

        public string? CourseTitle { get; set; }
    }
}
