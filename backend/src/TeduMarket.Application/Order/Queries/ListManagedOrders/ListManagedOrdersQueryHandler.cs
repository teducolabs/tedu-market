using Mediator;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Common.Paging;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Order.Queries.ListManagedOrders;

public sealed class ListManagedOrdersQueryHandler(ICurrentUser currentUser, IOrderReader orderReader)
    : IQueryHandler<ListManagedOrdersQuery, PagedResult<ManagedOrderDto>>
{
    public async ValueTask<PagedResult<ManagedOrderDto>> Handle(ListManagedOrdersQuery query, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(RoleNames.Admin))
        {
            throw new ForbiddenException("Chỉ Admin mới xem được danh sách Đơn");
        }

        var status = string.IsNullOrWhiteSpace(query.Status) ? null : query.Status;
        return await orderReader.ListManagedAsync(status, query.PageNumber, query.PageSize, cancellationToken);
    }
}
