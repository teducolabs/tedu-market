namespace TeduMarket.Domain.Coupon;

/// <summary>Giá của một khóa trong giỏ sau khi áp Coupon: Giá niêm yết và Giá cuối của khóa đó (đồng).</summary>
public sealed record CouponLinePrice(Guid CourseId, decimal Price, decimal FinalPrice);
