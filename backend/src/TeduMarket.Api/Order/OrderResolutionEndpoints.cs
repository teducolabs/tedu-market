using Mediator;
using TeduMarket.Api.Common;
using TeduMarket.Application.Order.Commands.ResolveOrder;

namespace TeduMarket.Api.Order;

/// <summary>Xử lý đơn của Admin (<c>POST /api/v1/orders/{orderId}/resolution</c>, T51, FR-33); Handler kiểm lại role.</summary>
public static class OrderResolutionEndpoints
{
    public static IEndpointRouteBuilder MapOrderResolutionEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapPost("/orders/{orderId:guid}/resolution", async (Guid orderId, ResolveOrderRequest request, IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new ResolveOrderCommand(orderId, request.Status), cancellationToken)))
            .WithTags("Order")
            .RequireAuthorization(AuthorizationPolicies.Admin)
            .Produces<TeduMarket.Application.Order.Commands.ResolveOrder.OrderResolutionDto>();

        return api;
    }
}

/// <summary>Body Xử lý đơn: <paramref name="Status"/> là <c>Paid</c> hoặc <c>Cancelled</c>.</summary>
public sealed record ResolveOrderRequest(string? Status);
