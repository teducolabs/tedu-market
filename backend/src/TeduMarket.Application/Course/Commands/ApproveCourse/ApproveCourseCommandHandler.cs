using Mediator;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Course;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Course.Commands.ApproveCourse;

public sealed class ApproveCourseCommandHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    CourseVersioning courseVersioning,
    IUnitOfWork unitOfWork,
    IThumbnailStorage thumbnailStorage,
    TimeProvider timeProvider)
    : ICommandHandler<ApproveCourseCommand, CourseDto>
{
    public async ValueTask<CourseDto> Handle(ApproveCourseCommand command, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(RoleNames.Admin))
        {
            throw new ForbiddenException("Chỉ Admin mới được duyệt Khóa học");
        }

        var course = await courseRepository.FindAsync(command.CourseId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy Khóa học");
        course.Approve(timeProvider.GetUtcNow());
        await courseVersioning.CaptureAsync(course, lessons: null, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return CourseAccess.ToDto(course, thumbnailStorage);
    }
}
