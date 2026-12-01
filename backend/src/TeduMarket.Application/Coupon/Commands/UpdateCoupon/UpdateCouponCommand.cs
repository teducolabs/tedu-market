using Mediator;

namespace TeduMarket.Application.Coupon.Commands.UpdateCoupon;

/// <summary>Admin sửa Coupon (FR-31); được đặt Hạn dùng ở quá khứ để kết thúc Coupon sớm.</summary>
/// <param name="CouponId">Id Coupon cần sửa.</param>
/// <param name="Code">Mã Coupon.</param>
/// <param name="DiscountPercent">Phần trăm giảm, 1-100.</param>
/// <param name="ExpiresAt">Hạn dùng.</param>
/// <param name="AppliesToAllCourses">Áp dụng mọi Khóa học.</param>
/// <param name="CourseIds">Khóa học áp dụng khi giới hạn khóa.</param>
public sealed record UpdateCouponCommand(
    Guid CouponId,
    string? Code,
    int DiscountPercent,
    DateTimeOffset? ExpiresAt,
    bool AppliesToAllCourses,
    IReadOnlyList<Guid>? CourseIds) : ICommand<CouponDto>;
