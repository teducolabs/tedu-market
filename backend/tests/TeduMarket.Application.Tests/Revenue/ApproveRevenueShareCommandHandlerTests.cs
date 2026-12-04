using Microsoft.Extensions.Time.Testing;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Revenue;
using TeduMarket.Application.Revenue.Commands.ApproveRevenueShare;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Tests.Revenue;

[Trait("Category", "Unit")]
public sealed class ApproveRevenueShareCommandHandlerTests
{
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 4, 5, 0, 0, TimeSpan.Zero));

    [Fact]
    public async Task Handle_PendingShare_ReturnsAmountAndBalanceFromReaderAsync()
    {
        // Arrange
        var instructorProfileId = Guid.NewGuid();
        var approver = new FakeRevenueShareApprover(new RevenueShareApprovalResult(RevenueShareApprovalOutcome.Approved, instructorProfileId, 70_000));
        var reader = new FakeRevenueShareReader(balance: 170_000);
        var user = new ShareUser(RoleNames.Admin);
        var handler = new ApproveRevenueShareCommandHandler(user, approver, reader, _clock);
        var shareId = Guid.NewGuid();

        // Act
        var result = await handler.Handle(new ApproveRevenueShareCommand(shareId), CancellationToken.None);

        // Assert
        Assert.Equal(shareId, result.RevenueShareId);
        Assert.Equal(instructorProfileId, result.InstructorProfileId);
        Assert.Equal(70_000, result.Amount);
        Assert.Equal(170_000, result.Balance);
        Assert.Equal(_clock.GetUtcNow(), result.ApprovedAt);
        Assert.Equal(user.UserId, approver.LastAdminId);
        Assert.Equal(instructorProfileId, reader.LastBalanceInstructorProfileId);
    }

    [Fact]
    public async Task Handle_ShareNotFound_ThrowsNotFoundAsync()
    {
        // Arrange
        var approver = new FakeRevenueShareApprover(new RevenueShareApprovalResult(RevenueShareApprovalOutcome.NotFound));
        var reader = new FakeRevenueShareReader();
        var handler = new ApproveRevenueShareCommandHandler(new ShareUser(RoleNames.Admin), approver, reader, _clock);

        // Act / Assert
        await Assert.ThrowsAsync<NotFoundException>(async () => await handler.Handle(new ApproveRevenueShareCommand(Guid.NewGuid()), CancellationToken.None));
        Assert.Equal(0, reader.BalanceCalls);
    }

    [Fact]
    public async Task Handle_ShareAlreadyApproved_ThrowsDomainErrorWithoutReadingBalanceAsync()
    {
        // Arrange
        var approver = new FakeRevenueShareApprover(new RevenueShareApprovalResult(RevenueShareApprovalOutcome.AlreadyApproved));
        var reader = new FakeRevenueShareReader();
        var handler = new ApproveRevenueShareCommandHandler(new ShareUser(RoleNames.Admin), approver, reader, _clock);

        // Act
        var error = await Assert.ThrowsAsync<DomainException>(async () => await handler.Handle(new ApproveRevenueShareCommand(Guid.NewGuid()), CancellationToken.None));

        // Assert
        Assert.Equal("REVENUE_SHARE_ALREADY_APPROVED", error.ErrorCode);
        Assert.Equal(0, reader.BalanceCalls);
    }

    [Theory]
    [InlineData(RoleNames.Student)]
    [InlineData(RoleNames.Instructor)]
    [InlineData(null)]
    public async Task Handle_NotAdmin_ThrowsForbiddenWithoutApprovingAsync(string? role)
    {
        // Arrange
        var approver = new FakeRevenueShareApprover(new RevenueShareApprovalResult(RevenueShareApprovalOutcome.Approved));
        var handler = new ApproveRevenueShareCommandHandler(new ShareUser(role), approver, new FakeRevenueShareReader(), _clock);

        // Act / Assert
        await Assert.ThrowsAsync<ForbiddenException>(async () => await handler.Handle(new ApproveRevenueShareCommand(Guid.NewGuid()), CancellationToken.None));
        Assert.Equal(0, approver.Calls);
    }
}
