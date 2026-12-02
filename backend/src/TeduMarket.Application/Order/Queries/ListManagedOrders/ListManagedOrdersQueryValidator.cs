using FluentValidation;
using TeduMarket.Domain.Order;

namespace TeduMarket.Application.Order.Queries.ListManagedOrders;

public sealed class ListManagedOrdersQueryValidator : AbstractValidator<ListManagedOrdersQuery>
{
    public ListManagedOrdersQueryValidator()
    {
        RuleFor(query => query.Status)
            .Must(status => status is null || Enum.TryParse<OrderStatus>(status, ignoreCase: false, out _))
            .WithMessage($"Trạng thái phải là một trong: {string.Join(", ", Enum.GetNames<OrderStatus>())}");
        RuleFor(query => query.PageNumber)
            .GreaterThanOrEqualTo(1).WithMessage("Số trang phải từ 1");
        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, ListManagedOrdersQuery.MaxPageSize).WithMessage($"Số dòng mỗi trang từ 1 đến {ListManagedOrdersQuery.MaxPageSize}");
    }
}
