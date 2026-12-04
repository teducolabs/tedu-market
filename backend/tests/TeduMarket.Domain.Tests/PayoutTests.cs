using TeduMarket.Domain.Common;
using TeduMarket.Domain.Revenue;

namespace TeduMarket.Domain.Tests;

public sealed class PayoutTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 4, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_ValidInput_StoresInstructorAmountCreatorAndTime()
    {
        // Arrange
        var instructorProfileId = Guid.NewGuid();
        var adminId = Guid.NewGuid();

        // Act
        var payout = Payout.Create(instructorProfileId, 500_000m, adminId, _now);

        // Assert
        Assert.NotEqual(Guid.Empty, payout.PayoutId);
        Assert.Equal(instructorProfileId, payout.InstructorProfileId);
        Assert.Equal(500_000m, payout.Amount);
        Assert.Equal(adminId, payout.CreatedByUserId);
        Assert.Equal(_now, payout.CreatedAt);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(10.5)]
    public void Create_AmountNotPositiveWholeNumber_Throws(double amount)
    {
        // Act
        var error = Assert.Throws<DomainException>(() => Payout.Create(Guid.NewGuid(), (decimal)amount, Guid.NewGuid(), _now));

        // Assert
        Assert.Equal("INVALID_PAYOUT", error.ErrorCode);
    }

    [Fact]
    public void Create_EmptyIds_Throws()
    {
        // Act / Assert
        Assert.Throws<DomainException>(() => Payout.Create(Guid.Empty, 1_000m, Guid.NewGuid(), _now));
        Assert.Throws<DomainException>(() => Payout.Create(Guid.NewGuid(), 1_000m, Guid.Empty, _now));
    }
}
