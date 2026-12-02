namespace TeduMarket.Application.Order.Queries.ListManagedOrders;

/// <summary>Đơn trong App quản trị: thêm Học viên, Nội dung chuyển khoản và các Chênh lệch tiền (mới nhất trước).</summary>
public sealed record ManagedOrderDto(
    Guid OrderId,
    string OrderCode,
    string Status,
    Guid StudentId,
    string? StudentEmail,
    string TransferContent,
    IReadOnlyList<OrderCourseDto> Items,
    string? CouponCode,
    decimal ListTotal,
    decimal DiscountAmount,
    decimal FinalPrice,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    IReadOnlyList<AmountDiscrepancyDto> AmountDiscrepancies);

/// <summary>Chênh lệch tiền của một lần Hook báo: <paramref name="Amount"/> dương là thừa, âm là thiếu.</summary>
public sealed record AmountDiscrepancyDto(decimal ExpectedAmount, decimal ReceivedAmount, decimal Amount, DateTimeOffset RecordedAt);
