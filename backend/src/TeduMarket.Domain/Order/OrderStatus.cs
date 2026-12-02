namespace TeduMarket.Domain.Order;

/// <summary>Trạng thái của Đơn; lưu và trả JSON đúng tên (glossary: Mới, Đang chờ, Đã thanh toán, Đã hủy, Hết hạn).</summary>
public enum OrderStatus
{
    New,
    OnHold,
    Paid,
    Cancelled,
    Expired,
}
