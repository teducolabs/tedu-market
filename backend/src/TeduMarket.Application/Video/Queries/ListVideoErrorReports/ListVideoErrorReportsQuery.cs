using Mediator;
using TeduMarket.Application.Common.Paging;

namespace TeduMarket.Application.Video.Queries.ListVideoErrorReports;

/// <summary>Admin xem mọi Báo lỗi video kèm Bài học liên quan, mới nhất trước (FR-50).</summary>
public sealed record ListVideoErrorReportsQuery(int PageNumber = 1, int PageSize = ListVideoErrorReportsQuery.DefaultPageSize)
    : IQuery<PagedResult<VideoErrorReportDto>>
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}
