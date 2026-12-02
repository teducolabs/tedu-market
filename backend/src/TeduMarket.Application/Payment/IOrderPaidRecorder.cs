using TeduMarket.Domain.Outbox;
using PaymentAggregate = TeduMarket.Domain.Payment.Payment;

namespace TeduMarket.Application.Payment;

/// <summary>Chuyển Đơn sang Đã thanh toán và ghi Payment cùng OutboxMessage trong một transaction (NFR-04, NFR-05).</summary>
public interface IOrderPaidRecorder
{
    /// <summary>
    /// UPDATE có điều kiện: chỉ Đơn Mới còn hạn hoặc Đang chờ mới sang Đã thanh toán; không dòng nào đổi thì không ghi gì.
    /// </summary>
    /// <returns><c>true</c> khi lần gọi này là lần chuyển sang Đã thanh toán; <c>false</c> khi Đơn đã đổi trạng thái trước đó.</returns>
    Task<bool> TryRecordPaidAsync(Guid orderId, PaymentAggregate payment, OutboxMessage message, DateTimeOffset now, CancellationToken cancellationToken);
}
