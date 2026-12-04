using Mediator;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Common.Paging;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Revenue.Queries.ListPayouts;

public sealed class ListPayoutsQueryHandler(ICurrentUser currentUser, IPayoutReader payoutReader)
    : IQueryHandler<ListPayoutsQuery, PagedResult<PayoutDto>>
{
    public async ValueTask<PagedResult<PayoutDto>> Handle(ListPayoutsQuery query, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(RoleNames.Admin))
        {
            throw new ForbiddenException("Chỉ Admin mới xem được danh sách Phiếu chi");
        }

        return await payoutReader.ListAsync(query.PageNumber, query.PageSize, cancellationToken);
    }
}
