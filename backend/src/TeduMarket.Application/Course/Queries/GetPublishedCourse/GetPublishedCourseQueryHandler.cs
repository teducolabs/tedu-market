using Mediator;
using TeduMarket.Application.Common.Exceptions;

namespace TeduMarket.Application.Course.Queries.GetPublishedCourse;

public sealed class GetPublishedCourseQueryHandler(IPublishedCourseReader reader)
    : IQueryHandler<GetPublishedCourseQuery, PublishedCourseDetailDto>
{
    public async ValueTask<PublishedCourseDetailDto> Handle(GetPublishedCourseQuery query, CancellationToken cancellationToken) =>
        await reader.FindBySlugAsync(query.Slug, cancellationToken)
        ?? throw new NotFoundException("Không tìm thấy khóa học");
}
