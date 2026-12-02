using Mediator;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Enrollment;
using TeduMarket.Application.Identity;
using TeduMarket.Application.Instructor;
using TeduMarket.Application.Order;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Course;

namespace TeduMarket.Application.Course.Commands.DeleteCourse;

public sealed class DeleteCourseCommandHandler(
    ICurrentUser currentUser,
    IInstructorProfileReader instructorProfileReader,
    ICourseRepository courseRepository,
    IEnrollmentReader enrollmentReader,
    IOrderReader orderReader,
    IUnitOfWork unitOfWork)
    : ICommandHandler<DeleteCourseCommand>
{
    public async ValueTask<Unit> Handle(DeleteCourseCommand command, CancellationToken cancellationToken)
    {
        CourseAccess.EnsureCanWrite(currentUser);
        var course = await courseRepository.FindAsync(command.CourseId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy Khóa học");
        await CourseAccess.EnsureCanModifyAsync(currentUser, instructorProfileReader, course, cancellationToken);
        if (await enrollmentReader.HasAnyForCourseAsync(course.CourseId, cancellationToken))
        {
            throw new DomainException("COURSE_HAS_ENROLLMENT", "Khóa học đã có Học viên mua, không thể xóa");
        }

        if (await orderReader.HasAnyForCourseAsync(course.CourseId, cancellationToken))
        {
            throw new DomainException("COURSE_HAS_ORDER", "Khóa học đã có trong Đơn, không thể xóa");
        }

        courseRepository.Remove(course);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
