using TeduMarket.Application.Coupon.Commands.CreateCoupon;
using TeduMarket.Application.Coupon.Commands.DeleteCoupon;
using TeduMarket.Application.Coupon.Commands.UpdateCoupon;

namespace TeduMarket.Application.Tests.Coupon;

[Trait("Category", "Unit")]
public sealed class CouponCommandValidatorTests
{
    private static readonly DateTimeOffset _expiresAt = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Validate_CreateValidAllCourses_ReturnsValid()
    {
        // Arrange / Act
        var result = new CreateCouponCommandValidator().Validate(new CreateCouponCommand("SALE-20", 20, _expiresAt, true, null));

        // Assert
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_CreateValidLimitedCourses_ReturnsValid()
    {
        // Arrange / Act
        var result = new CreateCouponCommandValidator().Validate(new CreateCouponCommand("sale_20", 20, _expiresAt, false, [Guid.NewGuid()]));

        // Assert
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("ab")]
    [InlineData("có dấu")]
    [InlineData("a b c")]
    [InlineData("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789")]
    public void Validate_CreateInvalidCode_ReturnsErrorOnCode(string? code)
    {
        // Arrange / Act
        var result = new CreateCouponCommandValidator().Validate(new CreateCouponCommand(code, 20, _expiresAt, true, null));

        // Assert
        Assert.Contains(result.Errors, error => error.PropertyName == "Code");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Validate_CreateDiscountPercentOutOfRange_ReturnsErrorOnDiscountPercent(int discountPercent)
    {
        // Arrange / Act
        var result = new CreateCouponCommandValidator().Validate(new CreateCouponCommand("SALE", discountPercent, _expiresAt, true, null));

        // Assert
        Assert.Contains(result.Errors, error => error.PropertyName == "DiscountPercent");
    }

    [Fact]
    public void Validate_CreateWithoutExpiresAt_ReturnsErrorOnExpiresAt()
    {
        // Arrange / Act
        var result = new CreateCouponCommandValidator().Validate(new CreateCouponCommand("SALE", 10, null, true, null));

        // Assert
        Assert.Contains(result.Errors, error => error.PropertyName == "ExpiresAt");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Validate_CreateLimitedWithoutCourses_ReturnsErrorOnCourseIdsOnlyWhenLimited(bool hasEmptyList)
    {
        // Arrange
        IReadOnlyList<Guid>? courseIds = hasEmptyList ? [] : null;

        // Act
        var result = new CreateCouponCommandValidator().Validate(new CreateCouponCommand("SALE", 10, _expiresAt, false, courseIds));

        // Assert
        Assert.Contains(result.Errors, error => error.PropertyName == "CourseIds");
    }

    [Fact]
    public void Validate_UpdateWithoutCouponId_ReturnsErrorOnCouponId()
    {
        // Arrange / Act
        var result = new UpdateCouponCommandValidator().Validate(new UpdateCouponCommand(Guid.Empty, "SALE", 10, _expiresAt, true, null));

        // Assert
        Assert.Contains(result.Errors, error => error.PropertyName == "CouponId");
    }

    [Fact]
    public void Validate_UpdateValid_ReturnsValid()
    {
        // Arrange / Act
        var result = new UpdateCouponCommandValidator().Validate(new UpdateCouponCommand(Guid.NewGuid(), "SALE", 10, _expiresAt, true, null));

        // Assert
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_DeleteWithoutCouponId_ReturnsErrorOnCouponId()
    {
        // Arrange / Act
        var result = new DeleteCouponCommandValidator().Validate(new DeleteCouponCommand(Guid.Empty));

        // Assert
        Assert.Contains(result.Errors, error => error.PropertyName == "CouponId");
    }
}
