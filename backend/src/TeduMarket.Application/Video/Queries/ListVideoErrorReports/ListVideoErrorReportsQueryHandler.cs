using Mediator;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Common.Paging;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Video.Queries.ListVideoErrorReports;

public sealed class ListVideoErrorReportsQueryHandler(ICurrentUser currentUser, IVideoErrorReportReader reportReader)
    : IQueryHandler<ListVideoErrorReportsQuery, PagedResult<VideoErrorReportDto>>
{
    public async ValueTask<PagedResult<VideoErrorReportDto>> Handle(ListVideoErrorReportsQuery query, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(RoleNames.Admin))
        {
            throw new ForbiddenException("Chỉ Admin mới xem được danh sách Báo lỗi video");
        }

        return await reportReader.ListAsync(query.PageNumber, query.PageSize, cancellationToken);
    }
}
