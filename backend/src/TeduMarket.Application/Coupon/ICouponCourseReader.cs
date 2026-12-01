namespace TeduMarket.Application.Coupon;

/// <summary>Cổng đọc Khóa học cho module Coupon (chỉ đọc, architecture §3).</summary>
public interface ICouponCourseReader
{
    /// <summary>Các Id trong <paramref name="courseIds"/> không có Khóa học tương ứng.</summary>
    Task<IReadOnlyList<Guid>> FindMissingCourseIdsAsync(IReadOnlyCollection<Guid> courseIds, CancellationToken cancellationToken);
}
