using FluentValidation;

namespace TeduMarket.Application.Video.Commands.SendVideoErrorReport;

public sealed class SendVideoErrorReportCommandValidator : AbstractValidator<SendVideoErrorReportCommand>
{
    public SendVideoErrorReportCommandValidator()
    {
        RuleFor(command => command.CourseId).NotEmpty().WithMessage("Cần chọn Khóa học");
        RuleFor(command => command.LessonId).NotEmpty().WithMessage("Cần chọn Bài học");
    }
}
