namespace TeduMarket.Domain.Coupon;

/// <summary>Một khóa trong giỏ khi tính giá: Khóa học và Giá niêm yết (đồng).</summary>
public sealed record CouponPriceLine(Guid CourseId, decimal Price);
