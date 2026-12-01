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
    /// Tính Giá cuối của giỏ khi áp Coupon: chỉ khóa được áp dụng mới giảm, mỗi khóa giảm
    /// Giá × Phần trăm giảm làm tròn xuống đồng (FR-07).
    /// </summary>
    /// <exception cref="Common.DomainException"><c>COUPON_EXPIRED</c> khi đã quá Hạn dùng; <c>COUPON_NOT_APPLICABLE</c> khi không khóa nào trong giỏ được áp dụng.</exception>
    public CouponPricing CalculatePricing(IReadOnlyCollection<CouponPriceLine> lines, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(lines);
        if (IsExpiredAt(now))
        {
            throw new Common.DomainException("COUPON_EXPIRED", "Coupon đã hết hạn");
        }

        var applicableLines = lines.Where(line => AppliesTo(line.CourseId)).ToList();
        if (applicableLines.Count == 0)
        {
            throw new Common.DomainException("COUPON_NOT_APPLICABLE", "Coupon không áp dụng cho khóa trong giỏ");
        }

        var listTotal = lines.Sum(line => line.Price);
        var discountAmount = applicableLines.Sum(line => Math.Floor(line.Price * DiscountPercent / 100m));
        return new CouponPricing(listTotal, discountAmount, listTotal - discountAmount);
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
