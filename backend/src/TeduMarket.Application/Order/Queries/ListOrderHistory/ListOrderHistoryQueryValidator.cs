using FluentValidation;

namespace TeduMarket.Application.Order.Queries.ListOrderHistory;

public sealed class ListOrderHistoryQueryValidator : AbstractValidator<ListOrderHistoryQuery>
{
    public ListOrderHistoryQueryValidator()
    {
        RuleFor(query => query.PageNumber)
            .GreaterThanOrEqualTo(1).WithMessage("Số trang phải từ 1");
        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, ListOrderHistoryQuery.MaxPageSize).WithMessage($"Số dòng mỗi trang từ 1 đến {ListOrderHistoryQuery.MaxPageSize}");
    }
}
