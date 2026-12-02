using Mediator;
using Microsoft.AspNetCore.Mvc;
using TeduMarket.Api.Common;
using TeduMarket.Application.Order;
using TeduMarket.Application.Order.Commands.Checkout;

namespace TeduMarket.Api.Order;

/// <summary>Đơn của chính Học viên (<c>/api/v1/orders</c>, T45, FR-08, FR-09, FR-30, NFR-10); Handler kiểm lại role.</summary>
public static class OrderEndpoints
{
    public const string IdempotencyKeyHeader = "Idempotency-Key";

    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/orders").WithTags("Order").RequireAuthorization(AuthorizationPolicies.Student);

        group.MapPost("/", async ([FromHeader(Name = IdempotencyKeyHeader)] string? idempotencyKey, IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new CheckoutCommand(idempotencyKey), cancellationToken)))
            .RequireRateLimiting(ApiPolicies.CheckoutRateLimitPolicy)
            .Produces<OrderDto>();

        return api;
    }
}
