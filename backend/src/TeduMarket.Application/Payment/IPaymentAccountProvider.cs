namespace TeduMarket.Application.Payment;

/// <summary>Tài khoản ngân hàng nhận tiền, lấy từ cấu hình <c>Payment</c> trong <c>appsettings.json</c> (FR-10).</summary>
public interface IPaymentAccountProvider
{
    /// <summary>Tài khoản nhận tiền; ném <see cref="InvalidOperationException"/> khi chưa cấu hình.</summary>
    PaymentAccount GetAccount();
}

/// <summary>Mã ngân hàng (BIN 6 số), số tài khoản và tên chủ tài khoản nhận tiền.</summary>
public sealed record PaymentAccount(string BankBin, string AccountNumber, string AccountName);
