namespace TeduMarket.Domain.Coupon;

/// <summary>Lý do Coupon không áp được cho giỏ: mã lỗi (<c>COUPON_EXPIRED</c>, <c>COUPON_NOT_APPLICABLE</c>) và thông điệp tiếng Việt.</summary>
public sealed record CouponIssue(string ErrorCode, string Message);
