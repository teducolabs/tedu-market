using FluentValidation;

namespace TeduMarket.Application.Revenue.Queries.ListPendingShares;

public sealed class ListPendingSharesQueryValidator : AbstractValidator<ListPendingSharesQuery>
{
    public ListPendingSharesQueryValidator()
    {
        RuleFor(query => query.PageNumber)
            .GreaterThanOrEqualTo(1).WithMessage("Số trang phải từ 1");
        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, ListPendingSharesQuery.MaxPageSize).WithMessage($"Số dòng mỗi trang từ 1 đến {ListPendingSharesQuery.MaxPageSize}");
    }
}
