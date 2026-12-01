using Mediator;
using TeduMarket.Api.Common;
using TeduMarket.Application.Coupon;
using TeduMarket.Application.Coupon.Commands.CreateCoupon;
using TeduMarket.Application.Coupon.Commands.DeleteCoupon;
using TeduMarket.Application.Coupon.Commands.UpdateCoupon;
using TeduMarket.Application.Coupon.Queries.ListCoupons;

namespace TeduMarket.Api.Coupon;

/// <summary>CRUD Coupon chỉ cho Admin (<c>/api/v1/coupons</c>, FR-31); Handler kiểm lại role.</summary>
public static class CouponEndpoints
{
    public static IEndpointRouteBuilder MapCouponEndpoints(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/coupons").WithTags("Coupons").RequireAuthorization(AuthorizationPolicies.Admin);

        group.MapGet("/", async (IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new ListCouponsQuery(), cancellationToken)))
            .Produces<IReadOnlyList<CouponDto>>();

        group.MapPost("/", async (SaveCouponRequest request, IMediator mediator, CancellationToken cancellationToken) =>
            {
                var coupon = await mediator.Send(
                    new CreateCouponCommand(request.Code, request.DiscountPercent, request.ExpiresAt, request.AppliesToAllCourses, request.CourseIds),
                    cancellationToken);
                return Results.Created($"/api/v1/coupons/{coupon.CouponId}", coupon);
            })
            .Produces<CouponDto>(StatusCodes.Status201Created);

        group.MapPut("/{couponId:guid}", async (Guid couponId, SaveCouponRequest request, IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new UpdateCouponCommand(couponId, request.Code, request.DiscountPercent, request.ExpiresAt, request.AppliesToAllCourses, request.CourseIds),
                    cancellationToken)))
            .Produces<CouponDto>();

        group.MapDelete("/{couponId:guid}", async (Guid couponId, IMediator mediator, CancellationToken cancellationToken) =>
        {
            await mediator.Send(new DeleteCouponCommand(couponId), cancellationToken);
            return Results.NoContent();
        });

        return api;
    }
}

/// <param name="Code">Mã Coupon (bắt buộc, 3-32 ký tự chữ, số, gạch ngang hoặc gạch dưới).</param>
/// <param name="DiscountPercent">Phần trăm giảm, 1-100.</param>
/// <param name="ExpiresAt">Hạn dùng (bắt buộc); khi tạo phải ở tương lai.</param>
/// <param name="AppliesToAllCourses">Áp dụng mọi Khóa học; false thì phải có ít nhất 1 Id trong <paramref name="CourseIds"/>.</param>
/// <param name="CourseIds">Id Khóa học áp dụng khi giới hạn khóa.</param>
public sealed record SaveCouponRequest(
    string? Code,
    int DiscountPercent,
    DateTimeOffset? ExpiresAt,
    bool AppliesToAllCourses,
    IReadOnlyList<Guid>? CourseIds);
