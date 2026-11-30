using Mediator;
using TeduMarket.Application.Identity;
using TeduMarket.Application.Instructor;
using TeduMarket.Domain.Course;

namespace TeduMarket.Application.Course.Queries.ListCourseRejections;

public sealed class ListCourseRejectionsQueryHandler(
    ICurrentUser currentUser,
    IInstructorProfileReader instructorProfileReader,
    ICourseRepository courseRepository,
    ICourseRejectionReader rejectionReader)
    : IQueryHandler<ListCourseRejectionsQuery, IReadOnlyList<CourseRejectionDto>>
{
    public async ValueTask<IReadOnlyList<CourseRejectionDto>> Handle(ListCourseRejectionsQuery query, CancellationToken cancellationToken)
    {
        await LessonAccess.FindCourseForModifyAsync(currentUser, instructorProfileReader, courseRepository, query.CourseId, cancellationToken);
        return await rejectionReader.ListByCourseAsync(query.CourseId, cancellationToken);
    }
}
