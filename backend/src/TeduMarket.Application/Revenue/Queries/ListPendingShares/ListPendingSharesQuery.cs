using Mediator;
using TeduMarket.Application.Common.Paging;

namespace TeduMarket.Application.Revenue.Queries.ListPendingShares;

/// <summary>Admin xem Khoản chia chờ duyệt, cũ nhất trước (FR-47).</summary>
public sealed record ListPendingSharesQuery(int PageNumber = 1, int PageSize = ListPendingSharesQuery.DefaultPageSize)
    : IQuery<PagedResult<PendingShareDto>>
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}
