using Mediator;
using TeduMarket.Application.Cart;
using TeduMarket.Application.Common.Paging;
using TeduMarket.Application.Identity;

namespace TeduMarket.Application.Order.Queries.ListOrderHistory;

public sealed class ListOrderHistoryQueryHandler(ICurrentUser currentUser, IOrderReader orderReader)
    : IQueryHandler<ListOrderHistoryQuery, PagedResult<OrderHistoryDto>>
{
    public async ValueTask<PagedResult<OrderHistoryDto>> Handle(ListOrderHistoryQuery query, CancellationToken cancellationToken)
    {
        var studentId = CartAccess.RequireStudentId(currentUser, "xem Lịch sử đơn");
        return await orderReader.ListOwnedAsync(studentId, query.PageNumber, query.PageSize, cancellationToken);
    }
}
