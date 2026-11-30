using Mediator;
using TeduMarket.Application.Identity;
using TeduMarket.Application.Instructor;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Course;

namespace TeduMarket.Application.Course.Commands.SetLessonPreview;

public sealed class SetLessonPreviewCommandHandler(
    ICurrentUser currentUser,
    IInstructorProfileReader instructorProfileReader,
    ICourseRepository courseRepository,
    ILessonRepository lessonRepository,
    CourseVersioning courseVersioning,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : ICommandHandler<SetLessonPreviewCommand, LessonDto>
{
    public async ValueTask<LessonDto> Handle(SetLessonPreviewCommand command, CancellationToken cancellationToken)
    {
        var course = await LessonAccess.FindCourseForModifyAsync(currentUser, instructorProfileReader, courseRepository, command.CourseId, cancellationToken);
        var lesson = await LessonAccess.FindLessonOfCourseAsync(lessonRepository, command.CourseId, command.LessonId, cancellationToken);
        lesson.SetPreview(command.IsPreview!.Value, timeProvider.GetUtcNow());
        await courseVersioning.OnContentChangedAsync(course, lessons: null, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return LessonAccess.ToDto(lesson);
    }
}
