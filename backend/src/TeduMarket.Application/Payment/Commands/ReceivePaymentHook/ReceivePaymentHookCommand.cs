using Mediator;

namespace TeduMarket.Application.Payment.Commands.ReceivePaymentHook;

/// <summary>Hook thanh toán báo tiền về (FR-12); mọi trường tùy chọn ở biên để Handler tự trả lỗi đúng định dạng Hook.</summary>
public sealed record ReceivePaymentHookCommand(string? ApiToken, string? TransferContent, decimal? Amount, string? TransactionReference)
    : ICommand<PaymentHookResult>;

/// <summary>Kết quả Hook: <see cref="ErrorCode"/> là <c>null</c> khi thành công (200), ngược lại là lỗi 400.</summary>
public sealed record PaymentHookResult(string? ErrorCode, string? ErrorMessage, string? OrderStatus)
{
    public static PaymentHookResult Success(string orderStatus) => new(null, null, orderStatus);

    public static PaymentHookResult Failure(string errorCode, string errorMessage) => new(errorCode, errorMessage, null);
}
