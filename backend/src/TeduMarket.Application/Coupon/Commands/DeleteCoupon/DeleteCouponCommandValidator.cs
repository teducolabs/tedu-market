using FluentValidation;

namespace TeduMarket.Application.Coupon.Commands.DeleteCoupon;

public sealed class DeleteCouponCommandValidator : AbstractValidator<DeleteCouponCommand>
{
    public DeleteCouponCommandValidator() =>
        RuleFor(command => command.CouponId).NotEmpty().WithMessage("Cần chọn Coupon");
}
