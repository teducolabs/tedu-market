namespace TeduMarket.Application.Coupon;

/// <param name="CouponId">Id Coupon.</param>
/// <param name="Code">Mã Coupon (viết hoa).</param>
/// <param name="DiscountPercent">Phần trăm giảm, 1-100.</param>
/// <param name="ExpiresAt">Hạn dùng.</param>
/// <param name="AppliesToAllCourses">Áp dụng mọi Khóa học; false thì chỉ các Khóa học trong <paramref name="Courses"/>.</param>
/// <param name="Courses">Khóa học áp dụng khi giới hạn khóa; rỗng khi áp dụng mọi Khóa học.</param>
public sealed record CouponDto(
    Guid CouponId,
    string Code,
    int DiscountPercent,
    DateTimeOffset ExpiresAt,
    bool AppliesToAllCourses,
    IReadOnlyList<CouponCourseDto> Courses);

/// <param name="CourseId">Id Khóa học.</param>
/// <param name="Title">Tiêu đề khóa học.</param>
public sealed record CouponCourseDto(Guid CourseId, string Title);
