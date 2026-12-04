using Mediator;
using Microsoft.AspNetCore.Mvc;
using TeduMarket.Api.Common;
using TeduMarket.Application.Common.Paging;
using TeduMarket.Application.Order;
using TeduMarket.Application.Order.Commands.Checkout;
using TeduMarket.Application.Order.Queries.GetOrder;
using TeduMarket.Application.Order.Queries.ListManagedOrders;
using TeduMarket.Application.Order.Queries.ListOrderHistory;
using TeduMarket.Application.Payment;
using TeduMarket.Application.Payment.Queries.GetOrderPayment;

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

        // Lịch sử đơn của chính Học viên (T52, FR-37).
        group.MapGet("/", async (int? pageNumber, int? pageSize, IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new ListOrderHistoryQuery(pageNumber ?? 1, pageSize ?? ListOrderHistoryQuery.DefaultPageSize), cancellationToken)))
            .Produces<PagedResult<OrderHistoryDto>>();

        // Trạng thái Đơn cho màn hình Thanh toán hỏi định kỳ (FR-11): không chịu rate limit Checkout vì phải gọi lặp.
        group.MapGet("/{orderId:guid}", async (Guid orderId, IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetOrderQuery(orderId), cancellationToken)))
            .Produces<OrderDto>();

        group.MapGet("/{orderId:guid}/payment", async (Guid orderId, IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetOrderPaymentQuery(orderId), cancellationToken)))
            .RequireRateLimiting(ApiPolicies.CheckoutRateLimitPolicy)
            .Produces<OrderPaymentDto>();

        // Admin xem mọi Đơn (T52, FR-24); tách khỏi /orders (Học viên) như /managed-courses.
        api.MapGet("/managed-orders", async (string? status, int? pageNumber, int? pageSize, IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new ListManagedOrdersQuery(status, pageNumber ?? 1, pageSize ?? ListManagedOrdersQuery.DefaultPageSize), cancellationToken)))
            .WithTags("Order")
            .RequireAuthorization(AuthorizationPolicies.Admin)
            .Produces<PagedResult<ManagedOrderDto>>();

        return api;
    }
}
