using Mediator;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Common.Paging;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Revenue.Queries.ListPendingShares;

public sealed class ListPendingSharesQueryHandler(ICurrentUser currentUser, IRevenueShareReader shareReader)
    : IQueryHandler<ListPendingSharesQuery, PagedResult<PendingShareDto>>
{
    public async ValueTask<PagedResult<PendingShareDto>> Handle(ListPendingSharesQuery query, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(RoleNames.Admin))
        {
            throw new ForbiddenException("Chỉ Admin mới xem được danh sách Khoản chia chờ duyệt");
        }

        return await shareReader.ListPendingAsync(query.PageNumber, query.PageSize, cancellationToken);
    }
}
