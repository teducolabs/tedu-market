using System.Text.RegularExpressions;

namespace TeduMarket.Domain.Coupon;

/// <summary>Mã giảm giá theo %, có Hạn dùng và giới hạn Khóa học; chỉ Admin tạo và sửa (FR-07, FR-31).</summary>
public sealed partial class Coupon
{
    public const int CodeMinLength = 3;
    public const int CodeMaxLength = 32;
    public const int DiscountPercentMin = 1;
    public const int DiscountPercentMax = 100;

    private readonly List<CouponCourse> _courses = [];

    private Coupon()
    {
    }

    public Guid CouponId { get; private set; }

    /// <summary>Mã Coupon đã chuẩn hóa viết hoa; unique nên không phân biệt hoa thường.</summary>
    public string Code { get; private set; } = string.Empty;

    public int DiscountPercent { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public bool AppliesToAllCourses { get; private set; }

    public IReadOnlyCollection<CouponCourse> Courses => _courses;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? UpdatedAt { get; private set; }

    public static Coupon Create(
        string? code,
        int discountPercent,
        DateTimeOffset expiresAt,
        bool appliesToAllCourses,
        IEnumerable<Guid>? courseIds,
        DateTimeOffset createdAt)
    {
        var coupon = new Coupon { CouponId = Guid.CreateVersion7(), CreatedAt = createdAt };
        coupon.Apply(code, discountPercent, expiresAt, appliesToAllCourses, courseIds);
        return coupon;
    }

    public void Update(
        string? code,
        int discountPercent,
        DateTimeOffset expiresAt,
        bool appliesToAllCourses,
        IEnumerable<Guid>? courseIds,
        DateTimeOffset updatedAt)
    {
        Apply(code, discountPercent, expiresAt, appliesToAllCourses, courseIds);
        UpdatedAt = updatedAt;
    }

    /// <summary>Khóa so sánh Mã Coupon không phân biệt hoa thường.</summary>
    public static string ToNormalizedCode(string code) => code.Trim().ToUpperInvariant();

    public bool IsExpiredAt(DateTimeOffset now) => now >= ExpiresAt;

    public bool AppliesTo(Guid courseId) => AppliesToAllCourses || _courses.Exists(course => course.CourseId == courseId);

    /// <summary>
    /// Lý do Coupon không áp được cho giỏ: <c>COUPON_EXPIRED</c> khi đã quá Hạn dùng (kiểm trước), rồi
    /// <c>COUPON_NOT_APPLICABLE</c> khi không khóa nào trong giỏ được áp dụng; <c>null</c> khi áp được (FR-07).
    /// </summary>
    public CouponIssue? FindIssue(IReadOnlyCollection<CouponPriceLine> lines, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(lines);
        if (IsExpiredAt(now))
        {
            return new CouponIssue("COUPON_EXPIRED", "Coupon đã hết hạn");
        }

        return lines.Any(line => AppliesTo(line.CourseId))
            ? null
            : new CouponIssue("COUPON_NOT_APPLICABLE", "Coupon không áp dụng cho khóa trong giỏ");
    }

    /// <summary>
    /// Tính Giá cuối của giỏ khi áp Coupon: chỉ khóa được áp dụng mới giảm, mỗi khóa giảm
    /// Giá × Phần trăm giảm làm tròn xuống đồng (FR-07).
    /// </summary>
    /// <exception cref="Common.DomainException">Theo <see cref="FindIssue"/>: <c>COUPON_EXPIRED</c> hoặc <c>COUPON_NOT_APPLICABLE</c>.</exception>
    public CouponPricing CalculatePricing(IReadOnlyCollection<CouponPriceLine> lines, DateTimeOffset now)
    {
        var issue = FindIssue(lines, now);
        if (issue is not null)
        {
            throw new Common.DomainException(issue.ErrorCode, issue.Message);
        }

        var listTotal = lines.Sum(line => line.Price);
        var discountAmount = lines.Where(line => AppliesTo(line.CourseId)).Sum(line => Math.Floor(line.Price * DiscountPercent / 100m));
        return new CouponPricing(listTotal, discountAmount, listTotal - discountAmount);
    }

    /// <summary>
    /// Giá cuối của từng khóa khi áp Coupon, cùng quy tắc làm tròn với <see cref="CalculatePricing"/>:
    /// tổng Giá cuối các dòng bằng Giá cuối của giỏ (FR-07, FR-08).
    /// </summary>
    /// <exception cref="Common.DomainException">Theo <see cref="FindIssue"/>: <c>COUPON_EXPIRED</c> hoặc <c>COUPON_NOT_APPLICABLE</c>.</exception>
    public IReadOnlyList<CouponLinePrice> CalculateLinePrices(IReadOnlyCollection<CouponPriceLine> lines, DateTimeOffset now)
    {
        var issue = FindIssue(lines, now);
        if (issue is not null)
        {
            throw new Common.DomainException(issue.ErrorCode, issue.Message);
        }

        return
        [
            .. lines.Select(line => new CouponLinePrice(
                line.CourseId,
                line.Price,
                AppliesTo(line.CourseId) ? line.Price - Math.Floor(line.Price * DiscountPercent / 100m) : line.Price)),
        ];
    }

    private void Apply(string? code, int discountPercent, DateTimeOffset expiresAt, bool appliesToAllCourses, IEnumerable<Guid>? courseIds)
    {
        var normalizedCode = NormalizeCode(code);
        if (discountPercent is < DiscountPercentMin or > DiscountPercentMax)
        {
            throw new Common.DomainException("INVALID_COUPON", $"Phần trăm giảm từ {DiscountPercentMin} đến {DiscountPercentMax}");
        }

        var distinctCourseIds = appliesToAllCourses ? [] : (courseIds ?? []).Distinct().ToList();
        if (!appliesToAllCourses && (distinctCourseIds.Count == 0 || distinctCourseIds.Contains(Guid.Empty)))
        {
            throw new Common.DomainException("INVALID_COUPON", "Coupon giới hạn khóa cần chọn ít nhất 1 Khóa học");
        }

        Code = normalizedCode;
        DiscountPercent = discountPercent;
        ExpiresAt = expiresAt;
        AppliesToAllCourses = appliesToAllCourses;
        _courses.RemoveAll(course => !distinctCourseIds.Contains(course.CourseId));
        foreach (var courseId in distinctCourseIds.Where(id => !_courses.Exists(course => course.CourseId == id)))
        {
            _courses.Add(new CouponCourse(CouponId, courseId));
        }
    }

    private static string NormalizeCode(string? code)
    {
        var normalized = code is null ? string.Empty : ToNormalizedCode(code);
        if (normalized.Length is < CodeMinLength or > CodeMaxLength || !CodePattern().IsMatch(normalized))
        {
            throw new Common.DomainException(
                "INVALID_COUPON",
                $"Mã Coupon gồm {CodeMinLength}-{CodeMaxLength} ký tự chữ, số, gạch ngang hoặc gạch dưới");
        }

        return normalized;
    }

    [GeneratedRegex("^[A-Z0-9_-]+$", RegexOptions.CultureInvariant)]
    private static partial Regex CodePattern();
}
