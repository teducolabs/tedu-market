using Mediator;

namespace TeduMarket.Application.Coupon.Commands.DeleteCoupon;

/// <summary>Admin xóa Coupon (FR-31).</summary>
public sealed record DeleteCouponCommand(Guid CouponId) : ICommand;
