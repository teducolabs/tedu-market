namespace TeduMarket.Domain.Order;

/// <summary>Một Khóa học trong Đơn (tên kỹ thuật nội bộ): giữ Giá niêm yết và Giá cuối lúc Checkout; thuộc Đơn, không đứng riêng.</summary>
public sealed class OrderItem
{
    private OrderItem()
    {
    }

    internal OrderItem(Guid orderId, OrderLine line)
    {
        OrderId = orderId;
        CourseId = line.CourseId;
        Price = line.Price;
        FinalPrice = line.FinalPrice;
    }

    public Guid OrderId { get; private set; }

    public Guid CourseId { get; private set; }

    /// <summary>Giá niêm yết của khóa lúc Checkout (đồng).</summary>
    public decimal Price { get; private set; }

    /// <summary>Giá cuối của khóa sau Coupon lúc Checkout (đồng).</summary>
    public decimal FinalPrice { get; private set; }

    /// <summary>Tỷ lệ chia (%) sao chép vào dòng lúc Đơn Đã thanh toán lần đầu, số nguyên 0-100; <c>null</c> khi Đơn chưa Đã thanh toán và không đổi về sau (FR-38).</summary>
    public int? ShareRate { get; private set; }
}
