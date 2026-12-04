using TeduMarket.Domain.Common;
using TeduMarket.Domain.Revenue;

namespace TeduMarket.Domain.Tests;

public sealed class RevenueShareTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 4, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_ValidInput_StoresPendingShareWithAmountAndRate()
    {
        // Arrange
        var orderId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var instructorProfileId = Guid.NewGuid();

        // Act
        var share = RevenueShare.Create(orderId, courseId, instructorProfileId, 200_000m, 70, _now);

        // Assert
        Assert.NotEqual(Guid.Empty, share.RevenueShareId);
        Assert.Equal(orderId, share.OrderId);
        Assert.Equal(courseId, share.CourseId);
        Assert.Equal(instructorProfileId, share.InstructorProfileId);
        Assert.Equal(140_000m, share.Amount);
        Assert.Equal(70, share.ShareRate);
        Assert.Equal(RevenueShareStatus.PendingShare, share.Status);
        Assert.Equal(_now, share.CreatedAt);
    }

    [Theory]
    [InlineData(100_001, 70, 70_000)]
    [InlineData(99_999, 33, 32_999)]
    [InlineData(100_000, 0, 0)]
    [InlineData(100_000, 100, 100_000)]
    [InlineData(0, 70, 0)]
    public void CalculateAmount_VariousInputs_RoundsDownToWholeDong(int finalPrice, int shareRate, int expected)
    {
        // Arrange & Act
        var amount = RevenueShare.CalculateAmount(finalPrice, shareRate);

        // Assert
        Assert.Equal(expected, amount);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void CalculateAmount_ShareRateOutOfRange_ThrowsDomainException(int shareRate)
    {
        // Arrange & Act
        var exception = Assert.Throws<DomainException>(() => RevenueShare.CalculateAmount(100_000m, shareRate));

        // Assert
        Assert.Equal("INVALID_REVENUE_SHARE", exception.ErrorCode);
    }

    [Fact]
    public void CalculateAmount_NegativeFinalPrice_ThrowsDomainException()
    {
        // Arrange & Act
        var exception = Assert.Throws<DomainException>(() => RevenueShare.CalculateAmount(-1m, 70));

        // Assert
        Assert.Equal("INVALID_REVENUE_SHARE", exception.ErrorCode);
    }

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    public void Create_EmptyIdentifier_ThrowsDomainException(bool emptyOrder, bool emptyCourse, bool emptyProfile)
    {
        // Arrange
        var orderId = emptyOrder ? Guid.Empty : Guid.NewGuid();
        var courseId = emptyCourse ? Guid.Empty : Guid.NewGuid();
        var profileId = emptyProfile ? Guid.Empty : Guid.NewGuid();

        // Act
        var exception = Assert.Throws<DomainException>(() => RevenueShare.Create(orderId, courseId, profileId, 100_000m, 70, _now));

        // Assert
        Assert.Equal("INVALID_REVENUE_SHARE", exception.ErrorCode);
    }
}
