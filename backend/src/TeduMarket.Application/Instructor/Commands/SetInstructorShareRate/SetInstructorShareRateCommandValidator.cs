using FluentValidation;
using TeduMarket.Domain.Instructor;

namespace TeduMarket.Application.Instructor.Commands.SetInstructorShareRate;

public sealed class SetInstructorShareRateCommandValidator : AbstractValidator<SetInstructorShareRateCommand>
{
    public SetInstructorShareRateCommandValidator()
    {
        RuleFor(command => command.InstructorProfileId).NotEmpty().WithMessage("Cần chọn Hồ sơ Instructor");
        RuleFor(command => command.ShareRate)
            .NotNull().WithMessage("Không được để trống")
            .InclusiveBetween(InstructorProfile.ShareRateMinimum, InstructorProfile.ShareRateMaximum)
            .WithMessage($"Phải là số nguyên từ {InstructorProfile.ShareRateMinimum} đến {InstructorProfile.ShareRateMaximum}");
    }
}
