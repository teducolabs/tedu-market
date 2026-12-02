using Mediator;

namespace TeduMarket.Application.Order.Commands.Checkout;

/// <summary>Học viên chuyển Giỏ hàng thành Đơn Mới (FR-08); cùng <paramref name="IdempotencyKey"/> chỉ tạo đúng 1 Đơn (FR-09).</summary>
/// <param name="IdempotencyKey">Khóa client sinh cho mỗi lần bấm Checkout (header <c>Idempotency-Key</c>).</param>
public sealed record CheckoutCommand(string? IdempotencyKey) : ICommand<OrderDto>;
