using TeduMarket.Domain.Common;
using TeduMarket.Domain.Order;

namespace TeduMarket.Domain.Tests;

[Trait("Category", "Unit")]
public sealed class OrderResolutionTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 2, 9, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(OrderStatus.OnHold, OrderStatus.Paid)]
    [InlineData(OrderStatus.Expired, OrderStatus.Paid)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Paid)]
    [InlineData(OrderStatus.New, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Paid, OrderStatus.Cancelled)]
    public void Create_AnyOtherStatusToPaidOrCancelled_KeepsWhoAndWhen(OrderStatus previous, OrderStatus status)
    {
        // Arrange
        var orderId = Guid.NewGuid();
        var adminId = Guid.NewGuid();

        // Act
        var resolution = OrderResolution.Create(orderId, adminId, previous, status, _now);

        // Assert
        Assert.NotEqual(Guid.Empty, resolution.OrderResolutionId);
        Assert.Equal(orderId, resolution.OrderId);
        Assert.Equal(adminId, resolution.ResolvedByUserId);
        Assert.Equal(previous, resolution.PreviousStatus);
        Assert.Equal(status, resolution.Status);
        Assert.Equal(_now, resolution.ResolvedAt);
    }

    [Theory]
    [InlineData(OrderStatus.New)]
    [InlineData(OrderStatus.OnHold)]
    [InlineData(OrderStatus.Expired)]
    public void Create_TargetNotPaidOrCancelled_Throws(OrderStatus status)
    {
        // Act
        var error = Assert.Throws<DomainException>(() =>
            OrderResolution.Create(Guid.NewGuid(), Guid.NewGuid(), OrderStatus.Paid, status, _now));

        // Assert
        Assert.Equal("INVALID_ORDER_RESOLUTION", error.ErrorCode);
    }

    [Theory]
    [InlineData(OrderStatus.Paid)]
    [InlineData(OrderStatus.Cancelled)]
    public void Create_SameStatusAsBefore_Throws(OrderStatus status)
    {
        // Act
        var error = Assert.Throws<DomainException>(() =>
            OrderResolution.Create(Guid.NewGuid(), Guid.NewGuid(), status, status, _now));

        // Assert
        Assert.Equal("ORDER_STATUS_UNCHANGED", error.ErrorCode);
    }

    [Fact]
    public void Create_EmptyIds_Throws()
    {
        // Act
        var error = Assert.Throws<DomainException>(() =>
            OrderResolution.Create(Guid.Empty, Guid.NewGuid(), OrderStatus.OnHold, OrderStatus.Paid, _now));

        // Assert
        Assert.Equal("INVALID_ORDER_RESOLUTION", error.ErrorCode);
    }
}
