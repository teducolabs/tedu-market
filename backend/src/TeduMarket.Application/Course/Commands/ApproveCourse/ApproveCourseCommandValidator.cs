using FluentValidation;

namespace TeduMarket.Application.Course.Commands.ApproveCourse;

public sealed class ApproveCourseCommandValidator : AbstractValidator<ApproveCourseCommand>
{
    public ApproveCourseCommandValidator() =>
        RuleFor(command => command.CourseId).NotEmpty().WithMessage("Cần chọn Khóa học");
}
