namespace TeduMarket.Domain.Order;

/// <summary>Một khóa khi tạo Đơn: Khóa học, Giá niêm yết và Giá cuối của khóa đó sau Coupon (đồng).</summary>
public sealed record OrderLine(Guid CourseId, decimal Price, decimal FinalPrice);
