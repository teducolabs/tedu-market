using Mediator;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Identity;

namespace TeduMarket.Application.Enrollment.Queries.ListMyCourses;

public sealed class ListMyCoursesQueryHandler(ICurrentUser currentUser, IEnrollmentReader enrollmentReader)
    : IQueryHandler<ListMyCoursesQuery, IReadOnlyList<MyCourseDto>>
{
    public async ValueTask<IReadOnlyList<MyCourseDto>> Handle(ListMyCoursesQuery query, CancellationToken cancellationToken)
    {
        var studentId = currentUser.UserId ?? throw new ForbiddenException("Cần đăng nhập để xem Khóa học của tôi");
        return await enrollmentReader.ListMyCoursesAsync(studentId, cancellationToken);
    }
}
