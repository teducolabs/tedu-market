using TeduMarket.Domain.Common;

namespace TeduMarket.Domain.Order;

/// <summary>Xử lý đơn: một lần Admin chuyển Đơn sang Đã thanh toán hoặc Đã hủy, giữ người thực hiện và trạng thái trước đó (FR-33); chỉ ghi, không sửa.</summary>
public sealed class OrderResolution
{
    private OrderResolution()
    {
    }

    public Guid OrderResolutionId { get; private set; }

    public Guid OrderId { get; private set; }

    /// <summary>Id người dùng của Admin thực hiện.</summary>
    public Guid ResolvedByUserId { get; private set; }

    /// <summary>Trạng thái của Đơn ngay trước khi chuyển.</summary>
    public OrderStatus PreviousStatus { get; private set; }

    /// <summary>Trạng thái Admin chọn: Đã thanh toán hoặc Đã hủy.</summary>
    public OrderStatus Status { get; private set; }

    public DateTimeOffset ResolvedAt { get; private set; }

    public static OrderResolution Create(Guid orderId, Guid resolvedByUserId, OrderStatus previousStatus, OrderStatus status, DateTimeOffset resolvedAt)
    {
        if (orderId == Guid.Empty || resolvedByUserId == Guid.Empty)
        {
            throw new DomainException("INVALID_ORDER_RESOLUTION", "Xử lý đơn cần Đơn và Admin thực hiện");
        }

        if (status is not (OrderStatus.Paid or OrderStatus.Cancelled))
        {
            throw new DomainException("INVALID_ORDER_RESOLUTION", "Admin chỉ chuyển Đơn sang Đã thanh toán hoặc Đã hủy");
        }

        if (previousStatus == status)
        {
            throw new DomainException("ORDER_STATUS_UNCHANGED", "Đơn đã ở trạng thái này");
        }

        return new OrderResolution
        {
            OrderResolutionId = Guid.CreateVersion7(),
            OrderId = orderId,
            ResolvedByUserId = resolvedByUserId,
            PreviousStatus = previousStatus,
            Status = status,
            ResolvedAt = resolvedAt,
        };
    }
}
