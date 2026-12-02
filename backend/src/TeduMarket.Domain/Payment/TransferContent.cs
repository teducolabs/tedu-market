namespace TeduMarket.Domain.Payment;

/// <summary>Nội dung chuyển khoản gắn với 1 Đơn (FR-10): chính Mã đơn, nên duy nhất theo <c>ux_orders_order_code</c> mà không cần cột mới.</summary>
public static class TransferContent
{
    /// <summary>Nội dung chuyển khoản của Đơn có <paramref name="orderCode"/>.</summary>
    public static string From(string orderCode)
    {
        if (string.IsNullOrWhiteSpace(orderCode))
        {
            throw new Common.DomainException("INVALID_ORDER", "Đơn chưa có Mã đơn");
        }

        return orderCode.Trim().ToUpperInvariant();
    }
}
