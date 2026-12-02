using Mediator;
using TeduMarket.Application.Common.Paging;

namespace TeduMarket.Application.Order.Queries.ListManagedOrders;

/// <summary>Admin xem mọi Đơn, lọc theo trạng thái; Đang chờ và Hết hạn xếp trước, rồi mới nhất trước (FR-24).</summary>
public sealed record ListManagedOrdersQuery(string? Status = null, int PageNumber = 1, int PageSize = ListManagedOrdersQuery.DefaultPageSize)
    : IQuery<PagedResult<ManagedOrderDto>>
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}
