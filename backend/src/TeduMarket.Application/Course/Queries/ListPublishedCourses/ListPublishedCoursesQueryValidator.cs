using FluentValidation;

namespace TeduMarket.Application.Course.Queries.ListPublishedCourses;

public sealed class ListPublishedCoursesQueryValidator : AbstractValidator<ListPublishedCoursesQuery>
{
    public ListPublishedCoursesQueryValidator()
    {
        RuleFor(query => query.Sort)
            .Must(sort => PublishedCourseSorts.All.Contains(sort)).WithMessage($"Cách sắp xếp phải là một trong: {string.Join(", ", PublishedCourseSorts.All)}");
        RuleFor(query => query.SearchText)
            .MaximumLength(ListPublishedCoursesQuery.MaxSearchTextLength).WithMessage($"Từ khóa tối đa {ListPublishedCoursesQuery.MaxSearchTextLength} ký tự");
        RuleFor(query => query.PageNumber)
            .GreaterThanOrEqualTo(1).WithMessage("Số trang phải từ 1");
        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, ListPublishedCoursesQuery.MaxPageSize).WithMessage($"Số dòng mỗi trang từ 1 đến {ListPublishedCoursesQuery.MaxPageSize}");
    }
}
