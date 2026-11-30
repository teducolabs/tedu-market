using Mediator;
using TeduMarket.Application.Identity;
using TeduMarket.Application.Instructor;
using TeduMarket.Domain.Course;

namespace TeduMarket.Application.Course.Queries.GetCourse;

public sealed class GetCourseQueryHandler(
    ICurrentUser currentUser,
    IInstructorProfileReader instructorProfileReader,
    ICourseRepository courseRepository,
    IThumbnailStorage thumbnailStorage)
    : IQueryHandler<GetCourseQuery, CourseDto>
{
    public async ValueTask<CourseDto> Handle(GetCourseQuery query, CancellationToken cancellationToken)
    {
        var course = await LessonAccess.FindCourseForModifyAsync(currentUser, instructorProfileReader, courseRepository, query.CourseId, cancellationToken);
        return CourseAccess.ToDto(course, thumbnailStorage);
    }
}
