using Mediator;
using TeduMarket.Application.Common.Paging;
using TeduMarket.Application.Identity;
using TeduMarket.Application.Instructor;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Course.Queries.ListManagedCourses;

public sealed class ListManagedCoursesQueryHandler(
    ICurrentUser currentUser,
    IInstructorProfileReader instructorProfileReader,
    IManagedCourseReader reader)
    : IQueryHandler<ListManagedCoursesQuery, PagedResult<ManagedCourseSummaryDto>>
{
    public async ValueTask<PagedResult<ManagedCourseSummaryDto>> Handle(ListManagedCoursesQuery query, CancellationToken cancellationToken)
    {
        CourseAccess.EnsureCanWrite(currentUser);
        var status = string.IsNullOrWhiteSpace(query.Status) ? null : query.Status;
        var searchText = string.IsNullOrWhiteSpace(query.SearchText) ? null : query.SearchText.Trim();
        if (currentUser.IsInRole(RoleNames.Admin))
        {
            return await reader.ListAsync(null, status, searchText, query.Sort, query.PageNumber, query.PageSize, cancellationToken);
        }

        // Instructor chưa có Hồ sơ Instructor thì chưa có khóa nào; không được rơi về "mọi khóa".
        return await CourseAccess.FindOwnProfileIdAsync(currentUser, instructorProfileReader, cancellationToken) is { } ownProfileId
            ? await reader.ListAsync(ownProfileId, status, searchText, query.Sort, query.PageNumber, query.PageSize, cancellationToken)
            : new PagedResult<ManagedCourseSummaryDto>([], query.PageNumber, query.PageSize, 0);
    }
}
