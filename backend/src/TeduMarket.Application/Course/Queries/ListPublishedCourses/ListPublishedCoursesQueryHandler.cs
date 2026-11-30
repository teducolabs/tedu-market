using Mediator;
using TeduMarket.Application.Common.Paging;

namespace TeduMarket.Application.Course.Queries.ListPublishedCourses;

public sealed class ListPublishedCoursesQueryHandler(IPublishedCourseReader reader)
    : IQueryHandler<ListPublishedCoursesQuery, PagedResult<PublishedCourseSummaryDto>>
{
    public async ValueTask<PagedResult<PublishedCourseSummaryDto>> Handle(ListPublishedCoursesQuery query, CancellationToken cancellationToken) =>
        await reader.ListAsync(query.CategoryId, PublishedCourseSearch.ToPrefixQuery(query.SearchText), query.Sort, query.PageNumber, query.PageSize, cancellationToken);
}
