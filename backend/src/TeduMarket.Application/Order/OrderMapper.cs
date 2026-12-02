namespace TeduMarket.Application.Order;

internal static class OrderMapper
{
    public static OrderDto ToDto(Domain.Order.Order order) =>
        new(
            order.OrderId,
            order.OrderCode,
            order.Status.ToString(),
            [.. order.Items.OrderBy(item => item.CourseId).Select(item => new OrderItemDto(item.CourseId, item.Price, item.FinalPrice))],
            order.CouponCode,
            order.ListTotal,
            order.DiscountAmount,
            order.FinalPrice,
            order.CreatedAt,
            order.ExpiresAt);
}
