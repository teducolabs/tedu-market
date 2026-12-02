using TeduMarket.Domain.Common;
using TeduMarket.Domain.Order;
using CartAggregate = TeduMarket.Domain.Cart.Cart;
using CouponAggregate = TeduMarket.Domain.Coupon.Coupon;
using CouponPriceLine = TeduMarket.Domain.Coupon.CouponPriceLine;
using OrderAggregate = TeduMarket.Domain.Order.Order;

namespace TeduMarket.Domain.Tests;

[Trait("Category", "Unit")]
public sealed class OrderTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 2, 9, 0, 0, TimeSpan.Zero);
    private readonly Guid _studentId = Guid.NewGuid();
    private readonly Guid _courseA = Guid.NewGuid();
    private readonly Guid _courseB = Guid.NewGuid();

    [Fact]
    public void Create_ValidLines_StartsNewWithTotalsAndFifteenMinuteExpiry()
    {
        // Arrange
        var lines = new[] { new OrderLine(_courseA, 100_000m, 90_000m), new OrderLine(_courseB, 200_000m, 200_000m) };

        // Act
        var order = OrderAggregate.Create(_studentId, "key-1", "SALE10", lines, _now);

        // Assert
        Assert.Equal(OrderStatus.New, order.Status);
        Assert.Equal(_studentId, order.StudentId);
        Assert.Equal("SALE10", order.CouponCode);
        Assert.Equal(300_000m, order.ListTotal);
        Assert.Equal(10_000m, order.DiscountAmount);
        Assert.Equal(290_000m, order.FinalPrice);
        Assert.Equal(_now.AddMinutes(15), order.ExpiresAt);
        Assert.Equal(2, order.Items.Count);
        Assert.Equal(OrderAggregate.OrderCodeLength, order.OrderCode.Length);
    }

    [Fact]
    public void Create_TwoOrders_GeneratesDifferentOrderCodes()
    {
        // Arrange
        var lines = new[] { new OrderLine(_courseA, 100_000m, 100_000m) };

        // Act
        var first = OrderAggregate.Create(_studentId, "key-1", null, lines, _now);
        var second = OrderAggregate.Create(_studentId, "key-2", null, lines, _now);

        // Assert
        Assert.NotEqual(first.OrderCode, second.OrderCode);
    }

    [Fact]
    public void Create_NoLines_ThrowsDomainException()
    {
        // Arrange
        OrderLine[] lines = [];

        // Act
        var act = () => OrderAggregate.Create(_studentId, "key-1", null, lines, _now);

        // Assert
        Assert.Equal("INVALID_ORDER", Assert.Throws<DomainException>(act).ErrorCode);
    }

    [Fact]
    public void Create_DuplicateCourse_ThrowsDomainException()
    {
        // Arrange
        var lines = new[] { new OrderLine(_courseA, 100m, 100m), new OrderLine(_courseA, 100m, 100m) };

        // Act
        var act = () => OrderAggregate.Create(_studentId, "key-1", null, lines, _now);

        // Assert
        Assert.Equal("INVALID_ORDER", Assert.Throws<DomainException>(act).ErrorCode);
    }

    [Fact]
    public void Create_FinalPriceAboveListPrice_ThrowsDomainException()
    {
        // Arrange
        var lines = new[] { new OrderLine(_courseA, 100m, 150m) };

        // Act
        var act = () => OrderAggregate.Create(_studentId, "key-1", null, lines, _now);

        // Assert
        Assert.Equal("INVALID_ORDER", Assert.Throws<DomainException>(act).ErrorCode);
    }

    [Fact]
    public void Create_EmptyStudent_ThrowsDomainException()
    {
        // Arrange
        var lines = new[] { new OrderLine(_courseA, 100m, 100m) };

        // Act
        var act = () => OrderAggregate.Create(Guid.Empty, "key-1", null, lines, _now);

        // Assert
        Assert.Equal("INVALID_ORDER", Assert.Throws<DomainException>(act).ErrorCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_BlankIdempotencyKey_ThrowsDomainException(string key)
    {
        // Arrange
        var lines = new[] { new OrderLine(_courseA, 100m, 100m) };

        // Act
        var act = () => OrderAggregate.Create(_studentId, key, null, lines, _now);

        // Assert
        Assert.Equal("INVALID_ORDER", Assert.Throws<DomainException>(act).ErrorCode);
    }

    [Fact]
    public void IsActiveAt_NewOrderBeforeExpiry_ReturnsTrue()
    {
        // Arrange
        var order = OrderAggregate.Create(_studentId, "key-1", null, [new OrderLine(_courseA, 100m, 100m)], _now);

        // Act
        var isActive = order.IsActiveAt(_now.AddMinutes(14));

        // Assert
        Assert.True(isActive);
    }

    [Fact]
    public void IsActiveAt_NewOrderAtExpiry_ReturnsFalse()
    {
        // Arrange
        var order = OrderAggregate.Create(_studentId, "key-1", null, [new OrderLine(_courseA, 100m, 100m)], _now);

        // Act
        var isActive = order.IsActiveAt(_now.AddMinutes(15));

        // Assert
        Assert.False(isActive);
    }

    [Fact]
    public void CalculateLinePrices_LimitedCoupon_DiscountsOnlyAppliedCoursesAndSumsToCartFinalPrice()
    {
        // Arrange
        var coupon = CouponAggregate.Create("SALE", 15, _now.AddDays(1), false, [_courseA], _now);
        var lines = new[] { new CouponPriceLine(_courseA, 99_999m), new CouponPriceLine(_courseB, 50_000m) };

        // Act
        var prices = coupon.CalculateLinePrices(lines, _now);
        var pricing = coupon.CalculatePricing(lines, _now);

        // Assert
        Assert.Equal(85_000m, prices.Single(price => price.CourseId == _courseA).FinalPrice);
        Assert.Equal(50_000m, prices.Single(price => price.CourseId == _courseB).FinalPrice);
        Assert.Equal(pricing.FinalPrice, prices.Sum(price => price.FinalPrice));
    }

    [Fact]
    public void CalculateLinePrices_ExpiredCoupon_ThrowsDomainException()
    {
        // Arrange
        var coupon = CouponAggregate.Create("SALE", 10, _now.AddDays(1), true, [], _now);

        // Act
        var act = () => coupon.CalculateLinePrices([new CouponPriceLine(_courseA, 100m)], _now.AddDays(2));

        // Assert
        Assert.Equal("COUPON_EXPIRED", Assert.Throws<DomainException>(act).ErrorCode);
    }

    [Fact]
    public void Clear_CartWithItemsAndCoupon_EmptiesItemsAndCoupon()
    {
        // Arrange
        var cart = CartAggregate.Create(_studentId, _now);
        cart.AddCourse(_courseA, _now);
        cart.ApplyCoupon("sale", _now);

        // Act
        cart.Clear(_now.AddMinutes(1));

        // Assert
        Assert.Empty(cart.Items);
        Assert.Null(cart.CouponCode);
        Assert.Equal(_now.AddMinutes(1), cart.UpdatedAt);
    }

    [Fact]
    public void CanReceivePaymentAt_NewOrderBeforeExpiry_ReturnsTrue()
    {
        // Arrange
        var order = OrderAggregate.Create(_studentId, "key-1", null, [new OrderLine(_courseA, 100_000m, 100_000m)], _now);

        // Act
        var canReceive = order.CanReceivePaymentAt(_now.AddMinutes(14));

        // Assert
        Assert.True(canReceive);
    }

    [Fact]
    public void CanReceivePaymentAt_NewOrderAtExpiry_ReturnsFalse()
    {
        // Arrange
        var order = OrderAggregate.Create(_studentId, "key-1", null, [new OrderLine(_courseA, 100_000m, 100_000m)], _now);

        // Act
        var canReceive = order.CanReceivePaymentAt(_now.AddMinutes(15));

        // Assert
        Assert.False(canReceive);
    }
}
