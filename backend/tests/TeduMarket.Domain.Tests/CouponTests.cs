using TeduMarket.Domain.Common;
using TeduMarket.Domain.Coupon;
using CouponAggregate = TeduMarket.Domain.Coupon.Coupon;

namespace TeduMarket.Domain.Tests;

[Trait("Category", "Unit")]
public sealed class CouponTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset _expiresAt = _now.AddDays(7);

    [Fact]
    public void Create_AllCourses_NormalizesCodeAndHasNoCourseLimit()
    {
        // Arrange / Act
        var coupon = CouponAggregate.Create("  tet-2027 ", 20, _expiresAt, true, [Guid.NewGuid()], _now);

        // Assert
        Assert.Equal("TET-2027", coupon.Code);
        Assert.Equal(20, coupon.DiscountPercent);
        Assert.Equal(_expiresAt, coupon.ExpiresAt);
        Assert.True(coupon.AppliesToAllCourses);
        Assert.Empty(coupon.Courses);
        Assert.Equal(_now, coupon.CreatedAt);
        Assert.Null(coupon.UpdatedAt);
    }

    [Fact]
    public void Create_LimitedCourses_KeepsDistinctCourses()
    {
        // Arrange
        var courseId = Guid.NewGuid();
        var otherCourseId = Guid.NewGuid();

        // Act
        var coupon = CouponAggregate.Create("SALE10", 10, _expiresAt, false, [courseId, otherCourseId, courseId], _now);

        // Assert
        Assert.Equivalent(new[] { courseId, otherCourseId }, coupon.Courses.Select(course => course.CourseId));
        Assert.All(coupon.Courses, course => Assert.Equal(coupon.CouponId, course.CouponId));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("có dấu")]
    [InlineData("có khoảng trắng")]
    [InlineData("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789")]
    public void Create_InvalidCode_ThrowsInvalidCoupon(string? code)
    {
        // Arrange / Act
        var act = () => CouponAggregate.Create(code, 10, _expiresAt, true, null, _now);

        // Assert
        Assert.Equal("INVALID_COUPON", Assert.Throws<DomainException>(act).ErrorCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    [InlineData(-5)]
    public void Create_DiscountPercentOutOfRange_ThrowsInvalidCoupon(int discountPercent)
    {
        // Arrange / Act
        var act = () => CouponAggregate.Create("SALE", discountPercent, _expiresAt, true, null, _now);

        // Assert
        Assert.Equal("INVALID_COUPON", Assert.Throws<DomainException>(act).ErrorCode);
    }

    [Fact]
    public void Create_LimitedWithoutCourses_ThrowsInvalidCoupon()
    {
        // Arrange / Act
        var act = () => CouponAggregate.Create("SALE", 10, _expiresAt, false, [], _now);

        // Assert
        Assert.Equal("INVALID_COUPON", Assert.Throws<DomainException>(act).ErrorCode);
    }

    [Fact]
    public void Update_ChangesFieldsAndReplacesCourses()
    {
        // Arrange
        var keptCourseId = Guid.NewGuid();
        var removedCourseId = Guid.NewGuid();
        var addedCourseId = Guid.NewGuid();
        var coupon = CouponAggregate.Create("OLD", 10, _expiresAt, false, [keptCourseId, removedCourseId], _now);
        var updatedAt = _now.AddHours(1);

        // Act
        coupon.Update("new", 50, _now.AddDays(1), false, [keptCourseId, addedCourseId], updatedAt);

        // Assert
        Assert.Equal("NEW", coupon.Code);
        Assert.Equal(50, coupon.DiscountPercent);
        Assert.Equal(_now.AddDays(1), coupon.ExpiresAt);
        Assert.Equivalent(new[] { keptCourseId, addedCourseId }, coupon.Courses.Select(course => course.CourseId));
        Assert.Equal(updatedAt, coupon.UpdatedAt);
    }

    [Fact]
    public void Update_ToAllCourses_ClearsCourseLimit()
    {
        // Arrange
        var coupon = CouponAggregate.Create("SALE", 10, _expiresAt, false, [Guid.NewGuid()], _now);

        // Act
        coupon.Update("SALE", 10, _expiresAt, true, null, _now);

        // Assert
        Assert.True(coupon.AppliesToAllCourses);
        Assert.Empty(coupon.Courses);
    }

    [Fact]
    public void Update_Invalid_KeepsPreviousValues()
    {
        // Arrange
        var coupon = CouponAggregate.Create("SALE", 10, _expiresAt, true, null, _now);

        // Act
        var act = () => coupon.Update("SALE", 0, _expiresAt, true, null, _now);

        // Assert
        Assert.Throws<DomainException>(act);
        Assert.Equal(10, coupon.DiscountPercent);
    }

    [Fact]
    public void ToNormalizedCode_CodesDifferingOnlyByCaseAndSpaces_ReturnSameKey()
    {
        // Arrange / Act
        var first = CouponAggregate.ToNormalizedCode(" tet ");
        var second = CouponAggregate.ToNormalizedCode("TET");

        // Assert
        Assert.Equal(second, first);
    }

    [Fact]
    public void FindIssue_ApplicableAndNotExpired_ReturnsNull()
    {
        // Arrange
        var courseId = Guid.NewGuid();
        var coupon = CouponAggregate.Create("SALE", 10, _expiresAt, false, [courseId], _now);

        // Act
        var issue = coupon.FindIssue([new CouponPriceLine(courseId, 100m)], _now);

        // Assert
        Assert.Null(issue);
    }

    [Fact]
    public void FindIssue_AtExpiry_ReturnsExpired()
    {
        // Arrange
        var coupon = CouponAggregate.Create("SALE", 10, _expiresAt, true, null, _now);

        // Act
        var issue = coupon.FindIssue([new CouponPriceLine(Guid.NewGuid(), 100m)], _expiresAt);

        // Assert
        Assert.Equal(new CouponIssue("COUPON_EXPIRED", "Coupon đã hết hạn"), issue);
    }

    [Fact]
    public void FindIssue_NoApplicableCourse_ReturnsNotApplicable()
    {
        // Arrange
        var coupon = CouponAggregate.Create("SALE", 10, _expiresAt, false, [Guid.NewGuid()], _now);

        // Act
        var issue = coupon.FindIssue([new CouponPriceLine(Guid.NewGuid(), 100m)], _now);

        // Assert
        Assert.Equal(new CouponIssue("COUPON_NOT_APPLICABLE", "Coupon không áp dụng cho khóa trong giỏ"), issue);
    }

    [Fact]
    public void CalculatePricing_AllCourses_DiscountsEveryLineRoundingDownPerLine()
    {
        // Arrange
        var coupon = CouponAggregate.Create("SALE", 15, _expiresAt, true, null, _now);
        var lines = new[] { new CouponPriceLine(Guid.NewGuid(), 199_999m), new CouponPriceLine(Guid.NewGuid(), 100_000m) };

        // Act
        var pricing = coupon.CalculatePricing(lines, _now);

        // Assert
        Assert.Equal(299_999m, pricing.ListTotal);
        Assert.Equal(29_999m + 15_000m, pricing.DiscountAmount);
        Assert.Equal(299_999m - 44_999m, pricing.FinalPrice);
    }

    [Fact]
    public void CalculatePricing_LimitedCourses_OnlyDiscountsApplicableLines()
    {
        // Arrange
        var applicableId = Guid.NewGuid();
        var coupon = CouponAggregate.Create("SALE", 50, _expiresAt, false, [applicableId], _now);
        var lines = new[] { new CouponPriceLine(applicableId, 400_000m), new CouponPriceLine(Guid.NewGuid(), 600_000m) };

        // Act
        var pricing = coupon.CalculatePricing(lines, _now);

        // Assert
        Assert.Equal(1_000_000m, pricing.ListTotal);
        Assert.Equal(200_000m, pricing.DiscountAmount);
        Assert.Equal(800_000m, pricing.FinalPrice);
    }

    [Fact]
    public void CalculatePricing_FullDiscount_GivesZeroFinalPrice()
    {
        // Arrange
        var coupon = CouponAggregate.Create("FREE", 100, _expiresAt, true, null, _now);

        // Act
        var pricing = coupon.CalculatePricing([new CouponPriceLine(Guid.NewGuid(), 500_000m)], _now);

        // Assert
        Assert.Equal(0m, pricing.FinalPrice);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void CalculatePricing_AtOrAfterExpiry_ThrowsCouponExpired(int secondsAfterExpiry)
    {
        // Arrange
        var coupon = CouponAggregate.Create("SALE", 10, _expiresAt, true, null, _now);

        // Act
        var act = () => coupon.CalculatePricing([new CouponPriceLine(Guid.NewGuid(), 100m)], _expiresAt.AddSeconds(secondsAfterExpiry));

        // Assert
        var exception = Assert.Throws<DomainException>(act);
        Assert.Equal("COUPON_EXPIRED", exception.ErrorCode);
        Assert.Equal("Coupon đã hết hạn", exception.Message);
    }

    [Fact]
    public void CalculatePricing_JustBeforeExpiry_StillApplies()
    {
        // Arrange
        var coupon = CouponAggregate.Create("SALE", 10, _expiresAt, true, null, _now);

        // Act
        var pricing = coupon.CalculatePricing([new CouponPriceLine(Guid.NewGuid(), 100m)], _expiresAt.AddSeconds(-1));

        // Assert
        Assert.Equal(10m, pricing.DiscountAmount);
    }

    [Fact]
    public void CalculatePricing_NoApplicableCourseInCart_ThrowsCouponNotApplicable()
    {
        // Arrange
        var coupon = CouponAggregate.Create("SALE", 10, _expiresAt, false, [Guid.NewGuid()], _now);

        // Act
        var act = () => coupon.CalculatePricing([new CouponPriceLine(Guid.NewGuid(), 100m)], _now);

        // Assert
        var exception = Assert.Throws<DomainException>(act);
        Assert.Equal("COUPON_NOT_APPLICABLE", exception.ErrorCode);
        Assert.Equal("Coupon không áp dụng cho khóa trong giỏ", exception.Message);
    }

    [Fact]
    public void CalculatePricing_ExpiredAndNotApplicable_ReportsExpiredFirst()
    {
        // Arrange
        var coupon = CouponAggregate.Create("SALE", 10, _expiresAt, false, [Guid.NewGuid()], _now);

        // Act
        var act = () => coupon.CalculatePricing([new CouponPriceLine(Guid.NewGuid(), 100m)], _expiresAt.AddDays(1));

        // Assert
        Assert.Equal("COUPON_EXPIRED", Assert.Throws<DomainException>(act).ErrorCode);
    }

    [Fact]
    public void CalculatePricing_EmptyCart_ThrowsCouponNotApplicable()
    {
        // Arrange
        var coupon = CouponAggregate.Create("SALE", 10, _expiresAt, true, null, _now);

        // Act
        var act = () => coupon.CalculatePricing([], _now);

        // Assert
        Assert.Equal("COUPON_NOT_APPLICABLE", Assert.Throws<DomainException>(act).ErrorCode);
    }
}
