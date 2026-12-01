using FluentValidation;

namespace TeduMarket.Application.Cart.Commands.AddCourseToCart;

public sealed class AddCourseToCartCommandValidator : AbstractValidator<AddCourseToCartCommand>
{
    public AddCourseToCartCommandValidator() =>
        RuleFor(command => command.CourseId).NotEmpty().WithMessage("Không được để trống");
}
