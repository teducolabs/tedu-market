using FluentValidation;

namespace TeduMarket.Application.Course.Commands.ResubmitCourse;

public sealed class ResubmitCourseCommandValidator : AbstractValidator<ResubmitCourseCommand>
{
    public ResubmitCourseCommandValidator() =>
        RuleFor(command => command.CourseId).NotEmpty().WithMessage("Cần chọn Khóa học");
}
