using FluentValidation;

namespace TeduMarket.Application.Coupon.Commands.CreateCoupon;

public sealed class CreateCouponCommandValidator : AbstractValidator<CreateCouponCommand>
{
    public CreateCouponCommandValidator() =>
        CouponCommandRules.AddCouponRules(
            this,
            command => command.Code,
            command => command.DiscountPercent,
            command => command.ExpiresAt,
            command => command.AppliesToAllCourses,
            command => command.CourseIds);
}
