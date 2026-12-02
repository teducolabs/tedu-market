using TeduMarket.Domain.Common;

namespace TeduMarket.Domain.Payment;

/// <summary>Bản ghi một lần Hook thanh toán báo tiền về cho 1 Đơn (FR-12); chỉ ghi, không sửa.</summary>
public sealed class Payment
{
    public const int TransactionReferenceMaxLength = 100;

    private Payment()
    {
    }

    public Guid PaymentId { get; private set; }

    public Guid OrderId { get; private set; }

    /// <summary>Số tiền Hook báo, đồng, số nguyên dương.</summary>
    public decimal Amount { get; private set; }

    /// <summary>Nội dung chuyển khoản Hook báo (đã chuẩn hóa theo <see cref="TransferContent"/>).</summary>
    public string TransferContent { get; private set; } = string.Empty;

    /// <summary>Mã giao dịch phía ngân hàng nếu Hook có gửi.</summary>
    public string? TransactionReference { get; private set; }

    public DateTimeOffset ReceivedAt { get; private set; }

    public static Payment Create(Guid orderId, decimal amount, string transferContent, string? transactionReference, DateTimeOffset receivedAt)
    {
        if (orderId == Guid.Empty || amount <= 0 || amount != decimal.Truncate(amount) || string.IsNullOrWhiteSpace(transferContent))
        {
            throw new DomainException("INVALID_PAYMENT", "Thanh toán cần Đơn, số tiền nguyên dương và nội dung chuyển khoản");
        }

        if (transactionReference is { Length: > TransactionReferenceMaxLength })
        {
            throw new DomainException("INVALID_PAYMENT", $"Mã giao dịch tối đa {TransactionReferenceMaxLength} ký tự");
        }

        return new Payment
        {
            PaymentId = Guid.CreateVersion7(),
            OrderId = orderId,
            Amount = amount,
            TransferContent = transferContent,
            TransactionReference = transactionReference,
            ReceivedAt = receivedAt,
        };
    }
}
