using TeduMarket.Domain.Common;
using PaymentAggregate = TeduMarket.Domain.Payment.Payment;

namespace TeduMarket.Domain.Tests;

[Trait("Category", "Unit")]
public sealed class PaymentTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 2, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_ValidValues_KeepsAmountContentAndReference()
    {
        // Arrange
        var orderId = Guid.NewGuid();

        // Act
        var payment = PaymentAggregate.Create(orderId, 150_000m, "ABCDEFGH23", "FT123", _now);

        // Assert
        Assert.NotEqual(Guid.Empty, payment.PaymentId);
        Assert.Equal(orderId, payment.OrderId);
        Assert.Equal(150_000m, payment.Amount);
        Assert.Equal("ABCDEFGH23", payment.TransferContent);
        Assert.Equal("FT123", payment.TransactionReference);
        Assert.Equal(_now, payment.ReceivedAt);
    }

    [Fact]
    public void Create_NoTransactionReference_AllowsNull()
    {
        // Arrange
        var orderId = Guid.NewGuid();

        // Act
        var payment = PaymentAggregate.Create(orderId, 1m, "ABCDEFGH23", null, _now);

        // Assert
        Assert.Null(payment.TransactionReference);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(100.5)]
    public void Create_InvalidAmount_ThrowsInvalidPayment(double amount)
    {
        // Arrange
        var orderId = Guid.NewGuid();

        // Act
        var act = () => PaymentAggregate.Create(orderId, (decimal)amount, "ABCDEFGH23", null, _now);

        // Assert
        Assert.Equal("INVALID_PAYMENT", Assert.Throws<DomainException>(act).ErrorCode);
    }

    [Fact]
    public void Create_EmptyOrderId_ThrowsInvalidPayment()
    {
        // Arrange
        var orderId = Guid.Empty;

        // Act
        var act = () => PaymentAggregate.Create(orderId, 1_000m, "ABCDEFGH23", null, _now);

        // Assert
        Assert.Equal("INVALID_PAYMENT", Assert.Throws<DomainException>(act).ErrorCode);
    }

    [Fact]
    public void Create_BlankTransferContent_ThrowsInvalidPayment()
    {
        // Arrange
        var orderId = Guid.NewGuid();

        // Act
        var act = () => PaymentAggregate.Create(orderId, 1_000m, " ", null, _now);

        // Assert
        Assert.Equal("INVALID_PAYMENT", Assert.Throws<DomainException>(act).ErrorCode);
    }

    [Fact]
    public void Create_TooLongTransactionReference_ThrowsInvalidPayment()
    {
        // Arrange
        var orderId = Guid.NewGuid();
        var reference = new string('x', PaymentAggregate.TransactionReferenceMaxLength + 1);

        // Act
        var act = () => PaymentAggregate.Create(orderId, 1_000m, "ABCDEFGH23", reference, _now);

        // Assert
        Assert.Equal("INVALID_PAYMENT", Assert.Throws<DomainException>(act).ErrorCode);
    }
}
