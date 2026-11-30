using FluentValidation;

namespace TeduMarket.Application.Course.Commands.RejectCourse;

public sealed class RejectCourseCommandValidator : AbstractValidator<RejectCourseCommand>
{
    public RejectCourseCommandValidator()
    {
        RuleFor(command => command.CourseId).NotEmpty().WithMessage("Cần chọn Khóa học");
        RuleFor(command => command.RejectionReason)
            .Must(reason => !string.IsNullOrWhiteSpace(reason)).WithMessage("Không được để trống")
            .Must(reason => reason is null || reason.Trim().Length <= Domain.Course.Course.RejectionReasonMaxLength)
            .WithMessage($"Tối đa {Domain.Course.Course.RejectionReasonMaxLength} ký tự");
    }
}
