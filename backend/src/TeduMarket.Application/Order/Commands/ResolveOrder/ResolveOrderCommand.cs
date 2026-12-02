using Mediator;

namespace TeduMarket.Application.Order.Commands.ResolveOrder;

/// <summary>Admin chuyển Đơn sang <see cref="Status"/> (<c>Paid</c> hoặc <c>Cancelled</c>), FR-33.</summary>
public sealed record ResolveOrderCommand(Guid OrderId, string? Status) : ICommand<OrderResolutionDto>;

/// <summary>Kết quả Xử lý đơn.</summary>
public sealed record OrderResolutionDto(
    Guid OrderId, string OrderCode, string PreviousStatus, string Status, Guid ResolvedByUserId, DateTimeOffset ResolvedAt);
