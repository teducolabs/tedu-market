namespace TeduMarket.Infrastructure.Payment;

/// <summary>Cấu hình mục <c>Payment</c>: tài khoản nhận tiền (không bí mật), đặt trong <c>appsettings.json</c> theo FR-10.</summary>
public sealed class PaymentOptions
{
    public const string SectionName = "Payment";

    /// <summary>Mã ngân hàng (BIN, 6 số).</summary>
    public string BankBin { get; set; } = string.Empty;

    public string AccountNumber { get; set; } = string.Empty;

    public string AccountName { get; set; } = string.Empty;
}
