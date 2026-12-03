using FluentValidation;

namespace TeduMarket.Application.Instructor.Commands.ClearInstructorShareRate;

public sealed class ClearInstructorShareRateCommandValidator : AbstractValidator<ClearInstructorShareRateCommand>
{
    public ClearInstructorShareRateCommandValidator()
    {
        RuleFor(command => command.InstructorProfileId).NotEmpty().WithMessage("Cần chọn Hồ sơ Instructor");
    }
}
