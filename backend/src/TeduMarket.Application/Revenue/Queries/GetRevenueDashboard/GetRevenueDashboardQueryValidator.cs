using FluentValidation;

namespace TeduMarket.Application.Revenue.Queries.GetRevenueDashboard;

public sealed class GetRevenueDashboardQueryValidator : AbstractValidator<GetRevenueDashboardQuery>
{
    public GetRevenueDashboardQueryValidator()
    {
        RuleFor(query => query.To)
            .GreaterThan(query => query.From!.Value).When(query => query.From is not null && query.To is not null)
            .WithMessage("Đến ngày phải sau Từ ngày");
    }
}
