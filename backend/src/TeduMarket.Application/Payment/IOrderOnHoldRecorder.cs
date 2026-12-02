using TeduMarket.Domain.Payment;
using PaymentAggregate = TeduMarket.Domain.Payment.Payment;

namespace TeduMarket.Application.Payment;

/// <summary>Ghi Payment (và Chênh lệch tiền nếu có) rồi đưa Đơn sang Đang chờ trong một transaction (FR-13, FR-53).</summary>
public interface IOrderOnHoldRecorder
{
    /// <summary>
    /// UPDATE có điều kiện: mọi Đơn chưa Đã thanh toán sang Đang chờ; không dòng nào đổi thì không ghi gì.
    /// </summary>
    /// <returns><c>true</c> khi Đơn đã sang (hoặc đang ở) Đang chờ và khoản tiền được ghi; <c>false</c> khi Đơn đã Đã thanh toán.</returns>
    Task<bool> TryRecordOnHoldAsync(Guid orderId, PaymentAggregate payment, AmountDiscrepancy? discrepancy, CancellationToken cancellationToken);
}
