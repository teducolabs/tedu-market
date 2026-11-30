using Mediator;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Course;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Course.Commands.RejectCourse;

public sealed class RejectCourseCommandHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    ICourseRejectionRepository rejectionRepository,
    IUnitOfWork unitOfWork,
    IThumbnailStorage thumbnailStorage,
    TimeProvider timeProvider)
    : ICommandHandler<RejectCourseCommand, CourseDto>
{
    public async ValueTask<CourseDto> Handle(RejectCourseCommand command, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(RoleNames.Admin))
        {
            throw new ForbiddenException("Chỉ Admin mới được từ chối Khóa học");
        }

        var course = await courseRepository.FindAsync(command.CourseId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy Khóa học");
        var now = timeProvider.GetUtcNow();
        course.Reject(command.RejectionReason, now);
        rejectionRepository.Add(CourseRejection.Create(course.CourseId, course.RejectionReason, currentUser.UserId ?? Guid.Empty, now));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return CourseAccess.ToDto(course, thumbnailStorage);
    }
}
