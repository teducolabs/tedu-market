using Dapper;
using Npgsql;
using TeduMarket.Application.Common.Paging;
using TeduMarket.Application.Order;
using TeduMarket.Application.Order.Queries.ListManagedOrders;
using TeduMarket.Application.Order.Queries.ListOrderHistory;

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

    private const string _ownedCountSql = "SELECT COUNT(*) FROM orders WHERE student_id = @StudentId";

    private const string _ownedListSql = """
        SELECT order_id AS OrderId, order_code AS OrderCode, status AS Status, coupon_code AS CouponCode,
               list_total AS ListTotal, discount_amount AS DiscountAmount, final_price AS FinalPrice,
               created_at AS CreatedAt, expires_at AS ExpiresAt
        FROM orders WHERE student_id = @StudentId
        ORDER BY created_at DESC, order_id
        LIMIT @PageSize OFFSET @Offset
        """;

    private const string _managedCountSql = "SELECT COUNT(*) FROM orders WHERE @Status::text IS NULL OR status = @Status";

    // Đang chờ và Hết hạn cần Admin xử lý nên xếp trước (ux.md luồng Đơn), mỗi nhóm mới nhất trước.
    private const string _managedListSql = """
        SELECT o.order_id AS OrderId, o.order_code AS OrderCode, o.status AS Status, o.student_id AS StudentId,
               u.email AS StudentEmail, o.coupon_code AS CouponCode,
               o.list_total AS ListTotal, o.discount_amount AS DiscountAmount, o.final_price AS FinalPrice,
               o.created_at AS CreatedAt, o.expires_at AS ExpiresAt
        FROM orders o
        LEFT JOIN users u ON u.id = o.student_id
        WHERE @Status::text IS NULL OR o.status = @Status
        ORDER BY (o.status IN ('OnHold', 'Expired')) DESC, o.created_at DESC, o.order_id
        LIMIT @PageSize OFFSET @Offset
        """;

    // Tên khóa lấy từ Bản đã duyệt gần nhất, cùng nguồn với Khóa học của tôi, để không lộ nội dung chưa duyệt.
    private const string _itemsOfOrdersSql = """
        SELECT i.order_id AS OrderId, i.course_id AS CourseId, COALESCE(v.snapshot->>'title', c.title) AS CourseTitle,
               i.price AS Price, i.final_price AS FinalPrice
        FROM order_items i
        JOIN courses c ON c.course_id = i.course_id
        LEFT JOIN last_approved_versions v ON v.course_id = i.course_id
        WHERE i.order_id = ANY(@OrderIds)
        ORDER BY i.order_id, i.course_id
        """;

    private const string _discrepanciesOfOrdersSql = """
        SELECT order_id AS OrderId, expected_amount AS ExpectedAmount, received_amount AS ReceivedAmount,
               amount AS Amount, recorded_at AS RecordedAt
        FROM amount_discrepancies
        WHERE order_id = ANY(@OrderIds)
        ORDER BY order_id, recorded_at DESC, amount_discrepancy_id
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

    public async Task<PagedResult<OrderHistoryDto>> ListOwnedAsync(Guid studentId, int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var totalCount = await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(_ownedCountSql, new { StudentId = studentId }, cancellationToken: cancellationToken));
        var rows = (await connection.QueryAsync<OrderRow>(new CommandDefinition(
            _ownedListSql, new { StudentId = studentId, PageSize = pageSize, Offset = (pageNumber - 1) * pageSize }, cancellationToken: cancellationToken))).AsList();
        var items = await LoadItemsAsync(connection, rows.ConvertAll(row => row.OrderId), cancellationToken);
        var orders = rows.ConvertAll(row => new OrderHistoryDto(
            row.OrderId, row.OrderCode, row.Status, items.GetValueOrDefault(row.OrderId) ?? [], row.CouponCode,
            row.ListTotal, row.DiscountAmount, row.FinalPrice, ToUtc(row.CreatedAt), ToUtc(row.ExpiresAt)));
        return new PagedResult<OrderHistoryDto>(orders, pageNumber, pageSize, totalCount);
    }

    public async Task<PagedResult<ManagedOrderDto>> ListManagedAsync(string? status, int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var totalCount = await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(_managedCountSql, new { Status = status }, cancellationToken: cancellationToken));
        var rows = (await connection.QueryAsync<ManagedOrderRow>(new CommandDefinition(
            _managedListSql, new { Status = status, PageSize = pageSize, Offset = (pageNumber - 1) * pageSize }, cancellationToken: cancellationToken))).AsList();
        var orderIds = rows.ConvertAll(row => row.OrderId);
        var items = await LoadItemsAsync(connection, orderIds, cancellationToken);
        var discrepancies = (await connection.QueryAsync<DiscrepancyRow>(new CommandDefinition(
                _discrepanciesOfOrdersSql, new { OrderIds = orderIds.ToArray() }, cancellationToken: cancellationToken)))
            .ToLookup(row => row.OrderId);
        var orders = rows.ConvertAll(row => new ManagedOrderDto(
            row.OrderId, row.OrderCode, row.Status, row.StudentId, row.StudentEmail, row.OrderCode,
            items.GetValueOrDefault(row.OrderId) ?? [], row.CouponCode, row.ListTotal, row.DiscountAmount, row.FinalPrice,
            ToUtc(row.CreatedAt), ToUtc(row.ExpiresAt),
            [.. discrepancies[row.OrderId].Select(d => new AmountDiscrepancyDto(d.ExpectedAmount, d.ReceivedAmount, d.Amount, ToUtc(d.RecordedAt)))]));
        return new PagedResult<ManagedOrderDto>(orders, pageNumber, pageSize, totalCount);
    }

    private static async Task<Dictionary<Guid, IReadOnlyList<OrderCourseDto>>> LoadItemsAsync(
        NpgsqlConnection connection, List<Guid> orderIds, CancellationToken cancellationToken)
    {
        var rows = await connection.QueryAsync<ItemRow>(new CommandDefinition(
            _itemsOfOrdersSql, new { OrderIds = orderIds.ToArray() }, cancellationToken: cancellationToken));
        return rows.GroupBy(row => row.OrderId).ToDictionary(
            group => group.Key,
            group => (IReadOnlyList<OrderCourseDto>)[.. group.Select(row => new OrderCourseDto(row.CourseId, row.CourseTitle, row.Price, row.FinalPrice))]);
    }

    private static DateTimeOffset ToUtc(DateTime value) => new(value, TimeSpan.Zero);

    private sealed record ManagedOrderRow(
        Guid OrderId, string OrderCode, string Status, Guid StudentId, string? StudentEmail, string? CouponCode,
        decimal ListTotal, decimal DiscountAmount, decimal FinalPrice, DateTime CreatedAt, DateTime ExpiresAt);

    private sealed record ItemRow(Guid OrderId, Guid CourseId, string CourseTitle, decimal Price, decimal FinalPrice);

    private sealed record DiscrepancyRow(Guid OrderId, decimal ExpectedAmount, decimal ReceivedAmount, decimal Amount, DateTime RecordedAt);

    private sealed record OrderRow(
        Guid OrderId, string OrderCode, string Status, string? CouponCode, decimal ListTotal, decimal DiscountAmount, decimal FinalPrice, DateTime CreatedAt, DateTime ExpiresAt);
}
