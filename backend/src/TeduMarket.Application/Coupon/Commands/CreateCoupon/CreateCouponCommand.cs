using Mediator;

namespace TeduMarket.Application.Coupon.Commands.CreateCoupon;

/// <summary>Admin tạo Coupon (FR-31).</summary>
/// <param name="Code">Mã Coupon.</param>
/// <param name="DiscountPercent">Phần trăm giảm, 1-100.</param>
/// <param name="ExpiresAt">Hạn dùng, phải ở tương lai.</param>
/// <param name="AppliesToAllCourses">Áp dụng mọi Khóa học.</param>
/// <param name="CourseIds">Khóa học áp dụng khi giới hạn khóa.</param>
public sealed record CreateCouponCommand(
    string? Code,
    int DiscountPercent,
    DateTimeOffset? ExpiresAt,
    bool AppliesToAllCourses,
    IReadOnlyList<Guid>? CourseIds) : ICommand<CouponDto>;
