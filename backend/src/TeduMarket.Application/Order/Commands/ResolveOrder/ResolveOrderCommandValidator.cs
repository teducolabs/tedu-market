using FluentValidation;
using TeduMarket.Domain.Order;

namespace TeduMarket.Application.Order.Commands.ResolveOrder;

public sealed class ResolveOrderCommandValidator : AbstractValidator<ResolveOrderCommand>
{
    public ResolveOrderCommandValidator()
    {
        RuleFor(command => command.OrderId).NotEmpty().WithMessage("Cần chọn Đơn");
        RuleFor(command => command.Status)
            .Must(status => status is nameof(OrderStatus.Paid) or nameof(OrderStatus.Cancelled))
            .WithMessage("Trạng thái phải là Paid hoặc Cancelled");
    }
}
