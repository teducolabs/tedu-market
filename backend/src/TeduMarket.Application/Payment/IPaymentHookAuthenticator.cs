namespace TeduMarket.Application.Payment;

/// <summary>Kiểm tra header <c>X-API-Token</c> của Hook thanh toán so với token cấp riêng trong cấu hình (NFR-07, NFR-22).</summary>
public interface IPaymentHookAuthenticator
{
    /// <summary>So sánh thời gian cố định; chưa cấu hình token thì mọi giá trị đều bị từ chối.</summary>
    bool IsValid(string? token);
}
