using Mediator;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Revenue.Commands.ApproveRevenueShare;

public sealed class ApproveRevenueShareCommandHandler(
    ICurrentUser currentUser,
    IRevenueShareApprover approver,
    IRevenueShareReader shareReader,
    TimeProvider timeProvider)
    : ICommandHandler<ApproveRevenueShareCommand, RevenueShareApprovalDto>
{
    public async ValueTask<RevenueShareApprovalDto> Handle(ApproveRevenueShareCommand command, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } adminId || !currentUser.IsInRole(RoleNames.Admin))
        {
            throw new ForbiddenException("Chỉ Admin mới được Duyệt Khoản chia");
        }

        var now = timeProvider.GetUtcNow();
        var result = await approver.TryApproveAsync(command.RevenueShareId, adminId, now, cancellationToken);
        switch (result.Outcome)
        {
            case RevenueShareApprovalOutcome.NotFound:
                throw new NotFoundException("Không tìm thấy Khoản chia");
            case RevenueShareApprovalOutcome.AlreadyApproved:
                throw new DomainException("REVENUE_SHARE_ALREADY_APPROVED", "Khoản chia này đã được duyệt");
        }

        var balance = await shareReader.GetBalanceAsync(result.InstructorProfileId, cancellationToken);
        return new RevenueShareApprovalDto(command.RevenueShareId, result.InstructorProfileId, result.Amount, balance, now);
    }
}
