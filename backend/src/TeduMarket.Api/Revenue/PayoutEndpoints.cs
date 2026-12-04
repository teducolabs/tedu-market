using Mediator;
using TeduMarket.Api.Common;
using TeduMarket.Application.Common.Paging;
using TeduMarket.Application.Revenue;
using TeduMarket.Application.Revenue.Commands.CreatePayout;
using TeduMarket.Application.Revenue.Queries.ListInstructorBalances;
using TeduMarket.Application.Revenue.Queries.ListPayouts;

namespace TeduMarket.Api.Revenue;

/// <summary>Admin xem Số dư Instructor, xem và Tạo phiếu chi (T62, FR-48); Handler kiểm lại role.</summary>
public static class PayoutEndpoints
{
    public static IEndpointRouteBuilder MapPayoutEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapGet("/instructor-balances", async (IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new ListInstructorBalancesQuery(), cancellationToken)))
            .WithTags("Payouts")
            .Produces<IReadOnlyList<InstructorBalanceDto>>()
            .RequireAuthorization(AuthorizationPolicies.Admin);

        var group = api.MapGroup("/payouts").WithTags("Payouts");

        group.MapGet("/", async (int? pageNumber, int? pageSize, IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new ListPayoutsQuery(pageNumber ?? 1, pageSize ?? ListPayoutsQuery.DefaultPageSize), cancellationToken)))
            .Produces<PagedResult<PayoutDto>>()
            .RequireAuthorization(AuthorizationPolicies.Admin);

        group.MapPost("/", async (CreatePayoutRequest request, IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new CreatePayoutCommand(request.InstructorProfileId, request.Amount), cancellationToken)))
            .Produces<PayoutCreationDto>()
            .RequireAuthorization(AuthorizationPolicies.Admin);

        return api;
    }
}

public sealed record CreatePayoutRequest(Guid InstructorProfileId, decimal? Amount);
