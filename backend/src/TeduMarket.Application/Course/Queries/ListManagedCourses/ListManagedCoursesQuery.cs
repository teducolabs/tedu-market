using Mediator;
using TeduMarket.Application.Common.Paging;

namespace TeduMarket.Application.Course.Queries.ListManagedCourses;

/// <summary>Admin xem mọi Khóa học, Instructor chỉ xem khóa của mình, ở mọi trạng thái; lọc theo trạng thái và Tiêu đề khóa học, sắp xếp theo cột (FR-19, FR-22).</summary>
public sealed record ListManagedCoursesQuery(
    int PageNumber = 1,
    int PageSize = ListManagedCoursesQuery.DefaultPageSize,
    string? Status = null,
    string? SearchText = null,
    string Sort = ManagedCourseSorts.Newest)
    : IQuery<PagedResult<ManagedCourseSummaryDto>>
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 50;
    public const int MaxSearchTextLength = 200;
}
