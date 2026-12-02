using Dapper;
using Npgsql;
using TeduMarket.Application.Order;

namespace TeduMarket.Infrastructure.Order;

internal sealed class OrderDapperReader(NpgsqlDataSource dataSource) : IOrderReader
{
    private const string _anyForCourseSql = "SELECT EXISTS (SELECT 1 FROM order_items WHERE course_id = @CourseId)";

    private const string _ownedOrderSql = """
        SELECT order_id AS OrderId, order_code AS OrderCode, status AS Status, coupon_code AS CouponCode,
               list_total AS ListTotal, discount_amount AS DiscountAmount, final_price AS FinalPrice,
               created_at AS CreatedAt, expires_at AS ExpiresAt
        FROM orders WHERE order_id = @OrderId AND student_id = @StudentId
        """;

    private const string _orderItemsSql = """
        SELECT course_id AS CourseId, price AS Price, final_price AS FinalPrice
        FROM order_items WHERE order_id = @OrderId ORDER BY course_id
        """;

    public async Task<bool> HasAnyForCourseAsync(Guid courseId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<bool>(
            new CommandDefinition(_anyForCourseSql, new { CourseId = courseId }, cancellationToken: cancellationToken));
    }

    public async Task<OrderDto?> FindOwnedAsync(Guid orderId, Guid studentId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<OrderRow>(
            new CommandDefinition(_ownedOrderSql, new { OrderId = orderId, StudentId = studentId }, cancellationToken: cancellationToken));
        if (row is null)
        {
            return null;
        }

        var items = (await connection.QueryAsync<OrderItemDto>(
            new CommandDefinition(_orderItemsSql, new { OrderId = orderId }, cancellationToken: cancellationToken))).AsList();
        return new OrderDto(
            row.OrderId, row.OrderCode, row.Status, items, row.CouponCode, row.ListTotal, row.DiscountAmount, row.FinalPrice, new DateTimeOffset(row.CreatedAt, TimeSpan.Zero), new DateTimeOffset(row.ExpiresAt, TimeSpan.Zero));
    }

    private sealed record OrderRow(
        Guid OrderId, string OrderCode, string Status, string? CouponCode, decimal ListTotal, decimal DiscountAmount, decimal FinalPrice, DateTime CreatedAt, DateTime ExpiresAt);
}
