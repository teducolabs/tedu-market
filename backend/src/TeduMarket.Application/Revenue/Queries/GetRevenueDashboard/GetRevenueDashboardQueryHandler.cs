using Mediator;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Revenue.Queries.GetRevenueDashboard;

public sealed class GetRevenueDashboardQueryHandler(ICurrentUser currentUser, IRevenueReader revenueReader)
    : IQueryHandler<GetRevenueDashboardQuery, RevenueDashboardDto>
{
    public async ValueTask<RevenueDashboardDto> Handle(GetRevenueDashboardQuery query, CancellationToken cancellationToken)
    {
        Guid? instructorUserId = null;
        if (!currentUser.IsInRole(RoleNames.Admin))
        {
            if (currentUser.UserId is not { } userId || !currentUser.IsInRole(RoleNames.Instructor))
            {
                throw new ForbiddenException("Chỉ Admin hoặc Instructor mới xem được Doanh thu");
            }

            instructorUserId = userId;
        }

        var items = await revenueReader.ListByInstructorAsync(query.From, query.To, instructorUserId, cancellationToken);
        return new RevenueDashboardDto(items, items.Sum(item => item.Revenue));
    }
}
