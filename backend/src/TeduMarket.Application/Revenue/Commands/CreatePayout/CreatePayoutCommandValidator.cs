using FluentValidation;

namespace TeduMarket.Application.Revenue.Commands.CreatePayout;

public sealed class CreatePayoutCommandValidator : AbstractValidator<CreatePayoutCommand>
{
    private const decimal _amountLimit = 1_000_000_000_000_000_000m;

    public CreatePayoutCommandValidator()
    {
        RuleFor(command => command.InstructorProfileId).NotEmpty().WithMessage("Cần chọn Instructor");
        RuleFor(command => command.Amount)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("Cần nhập số tiền")
            .Must(amount => amount > 0 && amount == decimal.Truncate(amount!.Value)).WithMessage("Số tiền phải là số nguyên dương")
            .Must(amount => amount < _amountLimit).WithMessage("Số tiền quá lớn");
    }
}
