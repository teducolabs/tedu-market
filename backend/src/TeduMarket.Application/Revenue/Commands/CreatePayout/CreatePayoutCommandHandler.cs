using Mediator;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Identity;
using TeduMarket.Domain.Revenue;

namespace TeduMarket.Application.Revenue.Commands.CreatePayout;

public sealed class CreatePayoutCommandHandler(
    ICurrentUser currentUser,
    IPayoutCreator payoutCreator,
    IRevenueShareReader shareReader,
    TimeProvider timeProvider)
    : ICommandHandler<CreatePayoutCommand, PayoutCreationDto>
{
    public async ValueTask<PayoutCreationDto> Handle(CreatePayoutCommand command, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } adminId || !currentUser.IsInRole(RoleNames.Admin))
        {
            throw new ForbiddenException("Chỉ Admin mới được Tạo phiếu chi");
        }

        var payout = Payout.Create(command.InstructorProfileId, command.Amount ?? 0, adminId, timeProvider.GetUtcNow());
        var outcome = await payoutCreator.TryCreateAsync(payout, cancellationToken);
        switch (outcome)
        {
            case PayoutCreationOutcome.InstructorNotFound:
                throw new NotFoundException("Không tìm thấy Instructor");
            case PayoutCreationOutcome.ExceedsBalance:
                throw new DomainException("PAYOUT_EXCEEDS_BALANCE", "Số tiền vượt Số dư của Instructor");
        }

        var balance = await shareReader.GetBalanceAsync(payout.InstructorProfileId, cancellationToken);
        return new PayoutCreationDto(payout.PayoutId, payout.InstructorProfileId, payout.Amount, balance, adminId, payout.CreatedAt);
    }
}
