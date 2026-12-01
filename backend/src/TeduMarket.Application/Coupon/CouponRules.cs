using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Domain.Coupon;

namespace TeduMarket.Application.Coupon;

internal static class CouponRules
{
    /// <summary>Mã Coupon đã có Coupon khác dùng thì trả lỗi 400 gắn vào trường <c>code</c> (FR-26).</summary>
    public static async Task EnsureCodeAvailableAsync(
        ICouponRepository couponRepository, string code, Guid? excludedCouponId, CancellationToken cancellationToken)
    {
        if (await couponRepository.ExistsWithCodeAsync(Domain.Coupon.Coupon.ToNormalizedCode(code), excludedCouponId, cancellationToken))
        {
            throw new RequestValidationException(new Dictionary<string, string[]> { ["code"] = ["Mã Coupon đã tồn tại"] });
        }
    }

    /// <summary>Khóa học giới hạn phải tồn tại, nếu không trả lỗi 400 gắn vào trường <c>courseIds</c>.</summary>
    public static async Task EnsureCoursesExistAsync(
        ICouponCourseReader courseReader, bool appliesToAllCourses, IReadOnlyCollection<Guid> courseIds, CancellationToken cancellationToken)
    {
        if (appliesToAllCourses || courseIds.Count == 0)
        {
            return;
        }

        if ((await courseReader.FindMissingCourseIdsAsync(courseIds, cancellationToken)).Count > 0)
        {
            throw new RequestValidationException(new Dictionary<string, string[]> { ["courseIds"] = ["Có Khóa học không còn tồn tại"] });
        }
    }

    /// <summary>Hạn dùng của Coupon mới phải ở tương lai (FR-26).</summary>
    public static void EnsureExpiresInFuture(DateTimeOffset expiresAt, DateTimeOffset now)
    {
        if (expiresAt <= now)
        {
            throw new RequestValidationException(new Dictionary<string, string[]> { ["expiresAt"] = ["Hạn dùng phải sau thời điểm hiện tại"] });
        }
    }
}
