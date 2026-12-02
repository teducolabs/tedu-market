namespace TeduMarket.Application.Order.Queries.ListOrderHistory;

/// <summary>Một dòng Lịch sử đơn: <paramref name="Status"/> là một trong New, OnHold, Paid, Cancelled, Expired.</summary>
public sealed record OrderHistoryDto(
    Guid OrderId,
    string OrderCode,
    string Status,
    IReadOnlyList<OrderCourseDto> Items,
    string? CouponCode,
    decimal ListTotal,
    decimal DiscountAmount,
    decimal FinalPrice,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt);
