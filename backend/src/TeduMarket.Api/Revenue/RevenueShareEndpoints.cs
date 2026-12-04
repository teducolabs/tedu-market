using Mediator;
using TeduMarket.Api.Common;
using TeduMarket.Application.Common.Paging;
using TeduMarket.Application.Revenue;
using TeduMarket.Application.Revenue.Commands.ApproveRevenueShare;
using TeduMarket.Application.Revenue.Queries.ListPendingShares;

namespace TeduMarket.Api.Revenue;

/// <summary>Admin xem Khoản chia chờ duyệt và Duyệt Khoản chia (<c>/api/v1/revenue-shares</c>, T61, FR-47); Handler kiểm lại role.</summary>
public static class RevenueShareEndpoints
{
    public static IEndpointRouteBuilder MapRevenueShareEndpoints(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/revenue-shares").WithTags("RevenueShares");

        group.MapGet("/pending", async (int? pageNumber, int? pageSize, IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new ListPendingSharesQuery(pageNumber ?? 1, pageSize ?? ListPendingSharesQuery.DefaultPageSize), cancellationToken)))
            .Produces<PagedResult<PendingShareDto>>()
            .RequireAuthorization(AuthorizationPolicies.Admin);

        group.MapPost("/{revenueShareId:guid}/approval", async (Guid revenueShareId, IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new ApproveRevenueShareCommand(revenueShareId), cancellationToken)))
            .Produces<RevenueShareApprovalDto>()
            .RequireAuthorization(AuthorizationPolicies.Admin);

        return api;
    }
}
