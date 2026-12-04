using Mediator;
using TeduMarket.Application.Common.Paging;

namespace TeduMarket.Application.Revenue.Queries.ListPayouts;

/// <summary>Admin xem Phiếu chi, mới nhất trước (FR-48).</summary>
public sealed record ListPayoutsQuery(int PageNumber = 1, int PageSize = ListPayoutsQuery.DefaultPageSize) : IQuery<PagedResult<PayoutDto>>
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}
