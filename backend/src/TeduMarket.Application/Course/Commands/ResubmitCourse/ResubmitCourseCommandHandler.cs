using Mediator;
using TeduMarket.Application.Identity;
using TeduMarket.Application.Instructor;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Course;

namespace TeduMarket.Application.Course.Commands.ResubmitCourse;

public sealed class ResubmitCourseCommandHandler(
    ICurrentUser currentUser,
    IInstructorProfileReader instructorProfileReader,
    ICourseRepository courseRepository,
    ILessonRepository lessonRepository,
    IUnitOfWork unitOfWork,
    IThumbnailStorage thumbnailStorage,
    TimeProvider timeProvider)
    : ICommandHandler<ResubmitCourseCommand, CourseDto>
{
    public async ValueTask<CourseDto> Handle(ResubmitCourseCommand command, CancellationToken cancellationToken)
    {
        var course = await LessonAccess.FindCourseForModifyAsync(currentUser, instructorProfileReader, courseRepository, command.CourseId, cancellationToken);
        var lessons = await lessonRepository.ListByCourseAsync(course.CourseId, cancellationToken);
        course.Resubmit(lessons.Count, timeProvider.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return CourseAccess.ToDto(course, thumbnailStorage);
    }
}
