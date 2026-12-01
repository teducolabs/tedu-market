using Mediator;
using TeduMarket.Api.Common;
using TeduMarket.Application.Cart;
using TeduMarket.Application.Cart.Commands.AddCourseToCart;
using TeduMarket.Application.Cart.Commands.ApplyCartCoupon;
using TeduMarket.Application.Cart.Commands.RemoveCartCoupon;
using TeduMarket.Application.Cart.Commands.RemoveCourseFromCart;
using TeduMarket.Application.Cart.Queries.GetCart;

namespace TeduMarket.Api.Cart;

/// <summary>Giỏ hàng của chính Học viên (<c>/api/v1/cart</c>, T43, FR-06, FR-07, FR-29, FR-30); không có tham số định danh Học viên, Handler kiểm lại role.</summary>
public static class CartEndpoints
{
    public static IEndpointRouteBuilder MapCartEndpoints(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/cart").WithTags("Cart").RequireAuthorization(AuthorizationPolicies.Student);

        group.MapGet("/", async (IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetCartQuery(), cancellationToken)))
            .Produces<CartDto>();

        group.MapPost("/items", async (AddCartItemRequest request, IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new AddCourseToCartCommand(request.CourseId), cancellationToken)))
            .Produces<CartDto>();

        group.MapDelete("/items/{courseId:guid}", async (Guid courseId, IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new RemoveCourseFromCartCommand(courseId), cancellationToken)))
            .Produces<CartDto>();

        group.MapPut("/coupon", async (ApplyCartCouponRequest request, IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new ApplyCartCouponCommand(request.Code), cancellationToken)))
            .Produces<CartDto>();

        group.MapDelete("/coupon", async (IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new RemoveCartCouponCommand(), cancellationToken)))
            .Produces<CartDto>();

        return api;
    }
}

/// <param name="CourseId">Id Khóa học Đã đăng cần thêm vào giỏ.</param>
public sealed record AddCartItemRequest(Guid CourseId);

/// <param name="Code">Mã Coupon (bắt buộc, không phân biệt hoa thường).</param>
public sealed record ApplyCartCouponRequest(string? Code);
