using TeduMarket.Domain.Common;

namespace TeduMarket.Domain.Payment;

/// <summary>Chênh lệch tiền: phần tiền thừa hoặc thiếu của 1 Thanh toán so với tổng Đơn (FR-13); chỉ ghi, không sửa.</summary>
public sealed class AmountDiscrepancy
{
    private AmountDiscrepancy()
    {
    }

    public Guid AmountDiscrepancyId { get; private set; }

    public Guid OrderId { get; private set; }

    /// <summary>Thanh toán (lần Hook báo) sinh ra chênh lệch này.</summary>
    public Guid PaymentId { get; private set; }

    /// <summary>Tổng Đơn (Giá cuối) lúc Hook báo, đồng.</summary>
    public decimal ExpectedAmount { get; private set; }

    /// <summary>Số tiền Hook báo, đồng.</summary>
    public decimal ReceivedAmount { get; private set; }

    /// <summary>Số tiền chênh: dương là thừa, âm là thiếu; khác 0.</summary>
    public decimal Amount { get; private set; }

    public DateTimeOffset RecordedAt { get; private set; }

    public static AmountDiscrepancy Create(Guid orderId, Guid paymentId, decimal expectedAmount, decimal receivedAmount, DateTimeOffset recordedAt)
    {
        if (orderId == Guid.Empty || paymentId == Guid.Empty || expectedAmount < 0 || receivedAmount <= 0 || expectedAmount == receivedAmount)
        {
            throw new DomainException("INVALID_AMOUNT_DISCREPANCY", "Chênh lệch tiền cần Đơn, Thanh toán và số tiền báo khác tổng Đơn");
        }

        return new AmountDiscrepancy
        {
            AmountDiscrepancyId = Guid.CreateVersion7(),
            OrderId = orderId,
            PaymentId = paymentId,
            ExpectedAmount = expectedAmount,
            ReceivedAmount = receivedAmount,
            Amount = receivedAmount - expectedAmount,
            RecordedAt = recordedAt,
        };
    }
}
