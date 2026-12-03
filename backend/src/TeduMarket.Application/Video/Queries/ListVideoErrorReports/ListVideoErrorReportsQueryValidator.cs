using FluentValidation;

namespace TeduMarket.Application.Video.Queries.ListVideoErrorReports;

public sealed class ListVideoErrorReportsQueryValidator : AbstractValidator<ListVideoErrorReportsQuery>
{
    public ListVideoErrorReportsQueryValidator()
    {
        RuleFor(query => query.PageNumber)
            .GreaterThanOrEqualTo(1).WithMessage("Số trang phải từ 1");
        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, ListVideoErrorReportsQuery.MaxPageSize).WithMessage($"Số dòng mỗi trang từ 1 đến {ListVideoErrorReportsQuery.MaxPageSize}");
    }
}
