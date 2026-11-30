using FluentValidation;
using TeduMarket.Domain.Course;

namespace TeduMarket.Application.Course.Queries.ListManagedCourses;

public sealed class ListManagedCoursesQueryValidator : AbstractValidator<ListManagedCoursesQuery>
{
    public ListManagedCoursesQueryValidator()
    {
        RuleFor(query => query.PageNumber)
            .GreaterThanOrEqualTo(1).WithMessage("Số trang phải từ 1");
        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, ListManagedCoursesQuery.MaxPageSize).WithMessage($"Số dòng mỗi trang từ 1 đến {ListManagedCoursesQuery.MaxPageSize}");
        RuleFor(query => query.Status)
            .Must(status => status is null || Enum.TryParse<CourseStatus>(status, ignoreCase: false, out _))
            .WithMessage($"Trạng thái phải là một trong: {string.Join(", ", Enum.GetNames<CourseStatus>())}");
        RuleFor(query => query.SearchText)
            .MaximumLength(ListManagedCoursesQuery.MaxSearchTextLength).WithMessage($"Từ khóa tối đa {ListManagedCoursesQuery.MaxSearchTextLength} ký tự");
        RuleFor(query => query.Sort)
            .Must(sort => ManagedCourseSorts.All.Contains(sort)).WithMessage($"Cách sắp xếp phải là một trong: {string.Join(", ", ManagedCourseSorts.All)}");
    }
}
