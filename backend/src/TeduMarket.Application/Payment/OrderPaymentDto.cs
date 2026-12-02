namespace TeduMarket.Application.Payment;

/// <summary>Thông tin Thanh toán của một Đơn Mới còn hạn: <paramref name="QrPayload"/> là chuỗi để web vẽ Mã QR.</summary>
public sealed record OrderPaymentDto(
    Guid OrderId,
    string OrderCode,
    decimal Amount,
    string TransferContent,
    string QrPayload,
    string BankBin,
    string AccountNumber,
    string AccountName,
    DateTimeOffset ExpiresAt);
