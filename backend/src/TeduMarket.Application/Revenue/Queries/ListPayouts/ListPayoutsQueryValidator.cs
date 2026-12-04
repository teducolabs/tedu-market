using FluentValidation;

namespace TeduMarket.Application.Revenue.Queries.ListPayouts;

public sealed class ListPayoutsQueryValidator : AbstractValidator<ListPayoutsQuery>
{
    public ListPayoutsQueryValidator()
    {
        RuleFor(query => query.PageNumber).GreaterThanOrEqualTo(1).WithMessage("Số trang phải từ 1");
        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, ListPayoutsQuery.MaxPageSize).WithMessage($"Số dòng mỗi trang từ 1 đến {ListPayoutsQuery.MaxPageSize}");
    }
}
