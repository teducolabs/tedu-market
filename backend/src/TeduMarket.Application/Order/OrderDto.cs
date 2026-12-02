namespace TeduMarket.Application.Order;

/// <summary>Đơn của Học viên: <paramref name="Status"/> là một trong New, OnHold, Paid, Cancelled, Expired.</summary>
public sealed record OrderDto(
    Guid OrderId,
    string OrderCode,
    string Status,
    IReadOnlyList<OrderItemDto> Items,
    string? CouponCode,
    decimal ListTotal,
    decimal DiscountAmount,
    decimal FinalPrice,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt);

/// <summary>Một khóa trong Đơn kèm Giá niêm yết và Giá cuối lúc Checkout.</summary>
public sealed record OrderItemDto(Guid CourseId, decimal Price, decimal FinalPrice);
