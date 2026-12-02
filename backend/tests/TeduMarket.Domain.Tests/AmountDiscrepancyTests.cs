using TeduMarket.Domain.Common;
using TeduMarket.Domain.Payment;

namespace TeduMarket.Domain.Tests;

[Trait("Category", "Unit")]
public sealed class AmountDiscrepancyTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 2, 9, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(100_000, 99_000, -1_000)]
    [InlineData(100_000, 101_500, 1_500)]
    public void Create_DifferentAmounts_KeepsSignedDifference(int expected, int received, int difference)
    {
        // Arrange
        var orderId = Guid.NewGuid();
        var paymentId = Guid.NewGuid();

        // Act
        var discrepancy = AmountDiscrepancy.Create(orderId, paymentId, expected, received, _now);

        // Assert
        Assert.NotEqual(Guid.Empty, discrepancy.AmountDiscrepancyId);
        Assert.Equal(orderId, discrepancy.OrderId);
        Assert.Equal(paymentId, discrepancy.PaymentId);
        Assert.Equal(expected, discrepancy.ExpectedAmount);
        Assert.Equal(received, discrepancy.ReceivedAmount);
        Assert.Equal(difference, discrepancy.Amount);
        Assert.Equal(_now, discrepancy.RecordedAt);
    }

    [Fact]
    public void Create_SameAmounts_Throws()
    {
        // Arrange
        var orderId = Guid.NewGuid();
        var paymentId = Guid.NewGuid();

        // Act
        var exception = Assert.Throws<DomainException>(() => AmountDiscrepancy.Create(orderId, paymentId, 100m, 100m, _now));

        // Assert
        Assert.Equal("INVALID_AMOUNT_DISCREPANCY", exception.ErrorCode);
    }

    [Fact]
    public void Create_EmptyIds_Throws()
    {
        // Arrange
        var empty = Guid.Empty;

        // Act
        var exception = Assert.Throws<DomainException>(() => AmountDiscrepancy.Create(empty, Guid.NewGuid(), 100m, 50m, _now));

        // Assert
        Assert.Equal("INVALID_AMOUNT_DISCREPANCY", exception.ErrorCode);
    }
}
