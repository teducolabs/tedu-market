namespace TeduMarket.Application.Cart;

/// <summary>Giỏ hàng của Học viên kèm Giá cuối; <paramref name="CouponIssue"/> khác <c>null</c> khi Coupon đang lưu không còn áp được (giảm 0).</summary>
public sealed record CartDto(
    IReadOnlyList<CartItemDto> Items,
    string? CouponCode,
    decimal ListTotal,
    decimal DiscountAmount,
    decimal FinalPrice,
    CartCouponIssueDto? CouponIssue);

/// <summary>Một khóa trong giỏ; nội dung và Giá lấy từ Bản đã duyệt gần nhất, mới thêm trước.</summary>
public sealed record CartItemDto(
    Guid CourseId,
    string Title,
    string Slug,
    decimal Price,
    string? ThumbnailUrl,
    string? InstructorDisplayName);

/// <summary>Lý do Coupon đang lưu trong giỏ không còn áp được: <c>COUPON_NOT_FOUND</c>, <c>COUPON_EXPIRED</c> hoặc <c>COUPON_NOT_APPLICABLE</c>.</summary>
public sealed record CartCouponIssueDto(string ErrorCode, string Message);
