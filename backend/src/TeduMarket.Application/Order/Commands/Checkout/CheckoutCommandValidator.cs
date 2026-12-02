using FluentValidation;

namespace TeduMarket.Application.Order.Commands.Checkout;

public sealed class CheckoutCommandValidator : AbstractValidator<CheckoutCommand>
{
    public CheckoutCommandValidator() =>
        RuleFor(command => command.IdempotencyKey)
            .NotEmpty().WithMessage("Không được để trống")
            .MaximumLength(Domain.Order.Order.IdempotencyKeyMaxLength).WithMessage($"Tối đa {Domain.Order.Order.IdempotencyKeyMaxLength} ký tự");
}
