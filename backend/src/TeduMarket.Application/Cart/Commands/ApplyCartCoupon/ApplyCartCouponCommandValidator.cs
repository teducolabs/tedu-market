using FluentValidation;

namespace TeduMarket.Application.Cart.Commands.ApplyCartCoupon;

public sealed class ApplyCartCouponCommandValidator : AbstractValidator<ApplyCartCouponCommand>
{
    public ApplyCartCouponCommandValidator() =>
        RuleFor(command => command.Code)
            .Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage("Không được để trống")
            .Must(value => string.IsNullOrWhiteSpace(value) || value.Trim().Length <= Domain.Coupon.Coupon.CodeMaxLength)
            .WithMessage($"Tối đa {Domain.Coupon.Coupon.CodeMaxLength} ký tự");
}
