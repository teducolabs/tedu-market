using TeduMarket.Domain.Common;
using CartAggregate = TeduMarket.Domain.Cart.Cart;

namespace TeduMarket.Domain.Tests;

[Trait("Category", "Unit")]
public sealed class CartTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_ValidStudent_StartsEmptyWithoutCoupon()
    {
        // Arrange
        var studentId = Guid.NewGuid();

        // Act
        var cart = CartAggregate.Create(studentId, _now);

        // Assert
        Assert.NotEqual(Guid.Empty, cart.CartId);
        Assert.Equal(studentId, cart.StudentId);
        Assert.Empty(cart.Items);
        Assert.Null(cart.CouponCode);
        Assert.Equal(_now, cart.CreatedAt);
    }

    [Fact]
    public void Create_EmptyStudent_ThrowsDomainException()
    {
        // Arrange / Act
        void Act() => CartAggregate.Create(Guid.Empty, _now);

        // Assert
        Assert.Equal("INVALID_CART", Assert.Throws<DomainException>(Act).ErrorCode);
    }

    [Fact]
    public void AddCourse_NewCourse_AddsItemAndReturnsTrue()
    {
        // Arrange
        var cart = CartAggregate.Create(Guid.NewGuid(), _now);
        var courseId = Guid.NewGuid();

        // Act
        var changed = cart.AddCourse(courseId, _now.AddMinutes(1));

        // Assert
        Assert.True(changed);
        Assert.True(cart.Contains(courseId));
        Assert.Equal(courseId, Assert.Single(cart.Items).CourseId);
        Assert.Equal(_now.AddMinutes(1), cart.UpdatedAt);
    }

    [Fact]
    public void AddCourse_CourseAlreadyInCart_KeepsSingleItemAndReturnsFalse()
    {
        // Arrange
        var cart = CartAggregate.Create(Guid.NewGuid(), _now);
        var courseId = Guid.NewGuid();
        cart.AddCourse(courseId, _now);

        // Act
        var changed = cart.AddCourse(courseId, _now.AddMinutes(1));

        // Assert
        Assert.False(changed);
        Assert.Single(cart.Items);
        Assert.Equal(_now, cart.UpdatedAt);
    }

    [Fact]
    public void AddCourse_EmptyCourse_ThrowsDomainException()
    {
        // Arrange
        var cart = CartAggregate.Create(Guid.NewGuid(), _now);

        // Act
        void Act() => cart.AddCourse(Guid.Empty, _now);

        // Assert
        Assert.Equal("INVALID_CART", Assert.Throws<DomainException>(Act).ErrorCode);
    }

    [Fact]
    public void RemoveCourse_CourseInCart_RemovesItAndKeepsCouponWhileOthersRemain()
    {
        // Arrange
        var cart = CartAggregate.Create(Guid.NewGuid(), _now);
        var removed = Guid.NewGuid();
        var kept = Guid.NewGuid();
        cart.AddCourse(removed, _now);
        cart.AddCourse(kept, _now);
        cart.ApplyCoupon("sale", _now);

        // Act
        var changed = cart.RemoveCourse(removed, _now.AddMinutes(1));

        // Assert
        Assert.True(changed);
        Assert.Equal([kept], cart.Items.Select(item => item.CourseId));
        Assert.Equal("SALE", cart.CouponCode);
    }

    [Fact]
    public void RemoveCourse_LastCourse_ClearsCoupon()
    {
        // Arrange
        var cart = CartAggregate.Create(Guid.NewGuid(), _now);
        var courseId = Guid.NewGuid();
        cart.AddCourse(courseId, _now);
        cart.ApplyCoupon("SALE", _now);

        // Act
        cart.RemoveCourse(courseId, _now.AddMinutes(1));

        // Assert
        Assert.Empty(cart.Items);
        Assert.Null(cart.CouponCode);
    }

    [Fact]
    public void RemoveCourse_CourseNotInCart_ReturnsFalseWithoutChange()
    {
        // Arrange
        var cart = CartAggregate.Create(Guid.NewGuid(), _now);
        cart.AddCourse(Guid.NewGuid(), _now);

        // Act
        var changed = cart.RemoveCourse(Guid.NewGuid(), _now.AddMinutes(1));

        // Assert
        Assert.False(changed);
        Assert.Single(cart.Items);
        Assert.Equal(_now, cart.UpdatedAt);
    }

    [Fact]
    public void ApplyCoupon_LowerCaseCode_StoresNormalizedCode()
    {
        // Arrange
        var cart = CartAggregate.Create(Guid.NewGuid(), _now);

        // Act
        cart.ApplyCoupon("  tet-2027 ", _now);

        // Assert
        Assert.Equal("TET-2027", cart.CouponCode);
    }

    [Fact]
    public void RemoveCoupon_CouponApplied_ClearsCode()
    {
        // Arrange
        var cart = CartAggregate.Create(Guid.NewGuid(), _now);
        cart.ApplyCoupon("SALE", _now);

        // Act
        cart.RemoveCoupon(_now.AddMinutes(1));

        // Assert
        Assert.Null(cart.CouponCode);
        Assert.Equal(_now.AddMinutes(1), cart.UpdatedAt);
    }
}
