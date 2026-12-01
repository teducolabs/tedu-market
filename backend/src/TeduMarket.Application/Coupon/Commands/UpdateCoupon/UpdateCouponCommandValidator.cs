using FluentValidation;

namespace TeduMarket.Application.Coupon.Commands.UpdateCoupon;

public sealed class UpdateCouponCommandValidator : AbstractValidator<UpdateCouponCommand>
{
    public UpdateCouponCommandValidator()
    {
        RuleFor(command => command.CouponId).NotEmpty().WithMessage("Cần chọn Coupon");
        CouponCommandRules.AddCouponRules(
            this,
            command => command.Code,
            command => command.DiscountPercent,
            command => command.ExpiresAt,
            command => command.AppliesToAllCourses,
            command => command.CourseIds);
    }
}
