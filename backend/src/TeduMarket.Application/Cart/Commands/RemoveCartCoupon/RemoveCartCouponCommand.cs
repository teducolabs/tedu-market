using Mediator;

namespace TeduMarket.Application.Cart.Commands.RemoveCartCoupon;

/// <summary>Học viên bỏ Coupon đang áp ở Giỏ hàng của mình; Giá cuối về tổng Giá (FR-07).</summary>
public sealed record RemoveCartCouponCommand : ICommand<CartDto>;
