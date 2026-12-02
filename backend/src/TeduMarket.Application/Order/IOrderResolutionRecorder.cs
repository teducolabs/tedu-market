using TeduMarket.Domain.Order;
using TeduMarket.Domain.Outbox;

namespace TeduMarket.Application.Order;

/// <summary>Chuyển Đơn theo Xử lý đơn của Admin và ghi các thay đổi kèm theo trong một transaction (FR-33, NFR-04, NFR-05).</summary>
public interface IOrderResolutionRecorder
{
    /// <summary>
    /// UPDATE có điều kiện: chỉ đổi khi Đơn còn đúng <see cref="OrderResolution.PreviousStatus"/>. Đã thanh toán ghi thêm
    /// <paramref name="paidMessage"/> (T50 tạo Enrollment từ đó); Đã hủy xóa Enrollment của các khóa trong Đơn khi Đơn đang Đã thanh toán.
    /// </summary>
    /// <returns><c>false</c> khi Đơn đã đổi trạng thái (hook hoặc Admin khác) từ lúc đọc; không ghi gì.</returns>
    Task<bool> TryRecordAsync(
        Domain.Order.Order order, OrderResolution resolution, OutboxMessage? paidMessage, CancellationToken cancellationToken);
}
