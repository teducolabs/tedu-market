using Mediator;
using TeduMarket.Application.Common.Paging;

namespace TeduMarket.Application.Course.Queries.ListPublishedCourses;

/// <summary>Khách hoặc Học viên mở <c>/courses</c>: khóa Đã đăng, phân trang, lọc Category, tìm theo từ khóa, sắp xếp theo giá hoặc ngày (FR-01, FR-44).</summary>
public sealed record ListPublishedCoursesQuery(
    Guid? CategoryId,
    string Sort = PublishedCourseSorts.Newest,
    int PageNumber = 1,
    int PageSize = ListPublishedCoursesQuery.DefaultPageSize,
    string? SearchText = null)
    : IQuery<PagedResult<PublishedCourseSummaryDto>>
{
    public const int DefaultPageSize = 12;
    public const int MaxPageSize = 50;
    public const int MaxSearchTextLength = 200;
}
