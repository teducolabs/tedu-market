using Mediator;
using TeduMarket.Application.Common.Paging;

namespace TeduMarket.Application.Order.Queries.ListOrderHistory;

/// <summary>Học viên xem Lịch sử đơn của chính mình, mới nhất trước (FR-37).</summary>
public sealed record ListOrderHistoryQuery(int PageNumber = 1, int PageSize = ListOrderHistoryQuery.DefaultPageSize)
    : IQuery<PagedResult<OrderHistoryDto>>
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 50;
}
