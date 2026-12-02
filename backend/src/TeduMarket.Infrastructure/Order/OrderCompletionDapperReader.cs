using Dapper;
using Npgsql;
using TeduMarket.Application.Order;

namespace TeduMarket.Infrastructure.Order;

internal sealed class OrderCompletionDapperReader(NpgsqlDataSource dataSource) : IOrderCompletionReader
{
    private const string _orderSql = """
        SELECT o.order_code AS OrderCode, u.email AS StudentEmail, o.final_price AS FinalPrice, o.status AS Status
        FROM orders o
        JOIN users u ON u.id = o.student_id
        WHERE o.order_id = @OrderId
        """;

    // Tên khóa lấy từ Bản đã duyệt gần nhất, cùng nguồn với Khóa học của tôi, để không lộ nội dung chưa duyệt.
    private const string _titlesSql = """
        SELECT COALESCE(v.snapshot->>'title', c.title)
        FROM order_items i
        JOIN courses c ON c.course_id = i.course_id
        LEFT JOIN last_approved_versions v ON v.course_id = i.course_id
        WHERE i.order_id = @OrderId
        ORDER BY 1
        """;

    public async Task<OrderCompletionDto?> FindAsync(Guid orderId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<OrderRow>(
            new CommandDefinition(_orderSql, new { OrderId = orderId }, cancellationToken: cancellationToken));
        if (row?.StudentEmail is null)
        {
            return null;
        }

        var titles = (await connection.QueryAsync<string>(
            new CommandDefinition(_titlesSql, new { OrderId = orderId }, cancellationToken: cancellationToken))).AsList();
        return new OrderCompletionDto(row.OrderCode, row.StudentEmail, titles, row.FinalPrice, row.Status);
    }

    private sealed record OrderRow(string OrderCode, string? StudentEmail, decimal FinalPrice, string Status);
}
