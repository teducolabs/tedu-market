using Mediator;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Revenue.Queries.ListInstructorBalances;

public sealed class ListInstructorBalancesQueryHandler(ICurrentUser currentUser, IRevenueShareReader shareReader)
    : IQueryHandler<ListInstructorBalancesQuery, IReadOnlyList<InstructorBalanceDto>>
{
    public async ValueTask<IReadOnlyList<InstructorBalanceDto>> Handle(ListInstructorBalancesQuery query, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(RoleNames.Admin))
        {
            throw new ForbiddenException("Chỉ Admin mới xem được Số dư của Instructor");
        }

        return await shareReader.ListInstructorBalancesAsync(cancellationToken);
    }
}
