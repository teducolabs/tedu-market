namespace TeduMarket.Domain.Coupon;

/// <summary>Kết quả áp Coupon: tổng Giá, Số tiền giảm và Giá cuối (đồng, số nguyên).</summary>
public sealed record CouponPricing(decimal ListTotal, decimal DiscountAmount, decimal FinalPrice);
