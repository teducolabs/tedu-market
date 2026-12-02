namespace TeduMarket.Infrastructure.Payment;

/// <summary>Cấu hình mục <c>PaymentHook</c>: <c>X-API-Token</c> cấp riêng cho Hook (bí mật, không commit; NFR-07, NFR-22).</summary>
public sealed class PaymentHookOptions
{
    public const string SectionName = "PaymentHook";

    public string ApiToken { get; set; } = string.Empty;
}
