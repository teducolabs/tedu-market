using Mediator;
using TeduMarket.Api.Common;
using TeduMarket.Application.Revenue;
using TeduMarket.Application.Revenue.Queries.GetRevenueDashboard;

namespace TeduMarket.Api.Revenue;

/// <summary>Dashboard Doanh thu theo Instructor và khoảng thời gian (T63, FR-25); Handler giới hạn Instructor ở phần của mình.</summary>
public static class RevenueEndpoints
{
    public static IEndpointRouteBuilder MapRevenueEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapGet("/revenue", async (DateTimeOffset? from, DateTimeOffset? to, IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetRevenueDashboardQuery(from, to), cancellationToken)))
            .WithTags("Revenue")
            .Produces<RevenueDashboardDto>()
            .RequireAuthorization(AuthorizationPolicies.InstructorOrAdmin);

        return api;
    }
}
