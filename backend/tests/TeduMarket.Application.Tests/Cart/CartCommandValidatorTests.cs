using TeduMarket.Application.Cart.Commands.AddCourseToCart;
using TeduMarket.Application.Cart.Commands.ApplyCartCoupon;

namespace TeduMarket.Application.Tests.Cart;

[Trait("Category", "Unit")]
public sealed class CartCommandValidatorTests
{
    [Fact]
    public void Validate_AddCourseWithId_ReturnsValid()
    {
        // Arrange / Act
        var result = new AddCourseToCartCommandValidator().Validate(new AddCourseToCartCommand(Guid.NewGuid()));

        // Assert
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_AddCourseEmptyId_ReturnsErrorOnCourseId()
    {
        // Arrange / Act
        var result = new AddCourseToCartCommandValidator().Validate(new AddCourseToCartCommand(Guid.Empty));

        // Assert
        Assert.Contains(result.Errors, error => error.PropertyName == "CourseId");
    }

    [Fact]
    public void Validate_ApplyCouponWithCode_ReturnsValid()
    {
        // Arrange / Act
        var result = new ApplyCartCouponCommandValidator().Validate(new ApplyCartCouponCommand("sale-20"));

        // Assert
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789")]
    public void Validate_ApplyCouponBlankOrTooLong_ReturnsErrorOnCode(string? code)
    {
        // Arrange / Act
        var result = new ApplyCartCouponCommandValidator().Validate(new ApplyCartCouponCommand(code));

        // Assert
        Assert.Contains(result.Errors, error => error.PropertyName == "Code");
    }
}
