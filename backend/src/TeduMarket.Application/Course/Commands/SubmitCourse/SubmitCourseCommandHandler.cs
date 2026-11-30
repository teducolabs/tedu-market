using Mediator;
using TeduMarket.Application.Identity;
using TeduMarket.Application.Instructor;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Course;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Course.Commands.SubmitCourse;

public sealed class SubmitCourseCommandHandler(
    ICurrentUser currentUser,
    IInstructorProfileReader instructorProfileReader,
    ICourseRepository courseRepository,
    ILessonRepository lessonRepository,
    CourseVersioning courseVersioning,
    IUnitOfWork unitOfWork,
    IThumbnailStorage thumbnailStorage,
    TimeProvider timeProvider)
    : ICommandHandler<SubmitCourseCommand, CourseDto>
{
    public async ValueTask<CourseDto> Handle(SubmitCourseCommand command, CancellationToken cancellationToken)
    {
        var course = await LessonAccess.FindCourseForModifyAsync(currentUser, instructorProfileReader, courseRepository, command.CourseId, cancellationToken);
        var lessons = await lessonRepository.ListByCourseAsync(course.CourseId, cancellationToken);
        course.Submit(lessons.Count, currentUser.IsInRole(RoleNames.Admin), timeProvider.GetUtcNow());
        if (course.Status == CourseStatus.Published)
        {
            await courseVersioning.CaptureAsync(course, lessons, cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return CourseAccess.ToDto(course, thumbnailStorage);
    }
}
