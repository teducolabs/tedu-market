using FluentValidation;

namespace TeduMarket.Application.Course.Commands.SubmitCourse;

public sealed class SubmitCourseCommandValidator : AbstractValidator<SubmitCourseCommand>
{
    public SubmitCourseCommandValidator() =>
        RuleFor(command => command.CourseId).NotEmpty().WithMessage("Cần chọn Khóa học");
}
