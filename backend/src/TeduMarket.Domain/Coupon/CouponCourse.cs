namespace TeduMarket.Domain.Coupon;

/// <summary>Một Khóa học mà Coupon giới hạn áp dụng (FR-31); thuộc Coupon, không đứng riêng.</summary>
public sealed class CouponCourse
{
    private CouponCourse()
    {
    }

    internal CouponCourse(Guid couponId, Guid courseId)
    {
        CouponId = couponId;
        CourseId = courseId;
    }

    public Guid CouponId { get; private set; }

    public Guid CourseId { get; private set; }
}
