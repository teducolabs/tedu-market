using Microsoft.Extensions.Time.Testing;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Revenue;
using TeduMarket.Application.Revenue.Commands.CreatePayout;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Tests.Revenue;

[Trait("Category", "Unit")]
public sealed class CreatePayoutCommandHandlerTests
{
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 4, 6, 0, 0, TimeSpan.Zero));

    [Fact]
    public async Task Handle_AmountWithinBalance_StoresPayoutWithCreatorAndReturnsNewBalanceAsync()
    {
        // Arrange
        var creator = new FakePayoutCreator(PayoutCreationOutcome.Created);
        var reader = new FakeRevenueShareReader(balance: 20_000);
        var user = new ShareUser(RoleNames.Admin);
        var handler = new CreatePayoutCommandHandler(user, creator, reader, _clock);
        var instructorProfileId = Guid.NewGuid();

        // Act
        var result = await handler.Handle(new CreatePayoutCommand(instructorProfileId, 50_000), CancellationToken.None);

        // Assert
        Assert.Equal(instructorProfileId, result.InstructorProfileId);
        Assert.Equal(50_000, result.Amount);
        Assert.Equal(20_000, result.Balance);
        Assert.Equal(user.UserId, result.CreatedByUserId);
        Assert.Equal(_clock.GetUtcNow(), result.CreatedAt);
        Assert.Equal(result.PayoutId, creator.LastPayout!.PayoutId);
        Assert.Equal(instructorProfileId, reader.LastBalanceInstructorProfileId);
    }

    [Fact]
    public async Task Handle_AmountExceedsBalance_ThrowsDomainErrorWithoutReadingBalanceAsync()
    {
        // Arrange
        var creator = new FakePayoutCreator(PayoutCreationOutcome.ExceedsBalance);
        var reader = new FakeRevenueShareReader();
        var handler = new CreatePayoutCommandHandler(new ShareUser(RoleNames.Admin), creator, reader, _clock);

        // Act
        var error = await Assert.ThrowsAsync<DomainException>(async () => await handler.Handle(new CreatePayoutCommand(Guid.NewGuid(), 50_000), CancellationToken.None));

        // Assert
        Assert.Equal("PAYOUT_EXCEEDS_BALANCE", error.ErrorCode);
        Assert.Equal(0, reader.BalanceCalls);
    }

    [Fact]
    public async Task Handle_InstructorNotFound_ThrowsNotFoundAsync()
    {
        // Arrange
        var handler = new CreatePayoutCommandHandler(
            new ShareUser(RoleNames.Admin), new FakePayoutCreator(PayoutCreationOutcome.InstructorNotFound), new FakeRevenueShareReader(), _clock);

        // Act / Assert
        await Assert.ThrowsAsync<NotFoundException>(async () => await handler.Handle(new CreatePayoutCommand(Guid.NewGuid(), 1_000), CancellationToken.None));
    }

    [Theory]
    [InlineData(RoleNames.Student)]
    [InlineData(RoleNames.Instructor)]
    [InlineData(null)]
    public async Task Handle_NotAdmin_ThrowsForbiddenWithoutCreatingAsync(string? role)
    {
        // Arrange
        var creator = new FakePayoutCreator(PayoutCreationOutcome.Created);
        var handler = new CreatePayoutCommandHandler(new ShareUser(role), creator, new FakeRevenueShareReader(), _clock);

        // Act / Assert
        await Assert.ThrowsAsync<ForbiddenException>(async () => await handler.Handle(new CreatePayoutCommand(Guid.NewGuid(), 1_000), CancellationToken.None));
        Assert.Equal(0, creator.Calls);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(null)]
    public async Task Handle_AmountNotPositive_ThrowsDomainErrorWithoutCreatingAsync(int? amount)
    {
        // Arrange
        var creator = new FakePayoutCreator(PayoutCreationOutcome.Created);
        var handler = new CreatePayoutCommandHandler(new ShareUser(RoleNames.Admin), creator, new FakeRevenueShareReader(), _clock);

        // Act
        var error = await Assert.ThrowsAsync<DomainException>(async () => await handler.Handle(new CreatePayoutCommand(Guid.NewGuid(), amount), CancellationToken.None));

        // Assert
        Assert.Equal("INVALID_PAYOUT", error.ErrorCode);
        Assert.Equal(0, creator.Calls);
    }
}
