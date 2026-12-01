using System.Linq.Expressions;
using FluentValidation;

namespace TeduMarket.Application.Coupon;

internal static class CouponCommandRules
{
    /// <summary>Quy tắc kiểm tra dữ liệu vào chung cho tạo và sửa Coupon, lỗi gắn từng trường (FR-26).</summary>
    public static void AddCouponRules<TCommand>(
        AbstractValidator<TCommand> validator,
        Expression<Func<TCommand, string?>> code,
        Expression<Func<TCommand, int>> discountPercent,
        Expression<Func<TCommand, DateTimeOffset?>> expiresAt,
        Func<TCommand, bool> appliesToAllCourses,
        Expression<Func<TCommand, IReadOnlyList<Guid>?>> courseIds)
    {
        validator.RuleFor(code)
            .Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage("Không được để trống")
            .Must(value => string.IsNullOrWhiteSpace(value) || value.Trim().Length <= Domain.Coupon.Coupon.CodeMaxLength)
            .WithMessage($"Tối đa {Domain.Coupon.Coupon.CodeMaxLength} ký tự")
            .Must(value => string.IsNullOrWhiteSpace(value) || value.Trim().Length >= Domain.Coupon.Coupon.CodeMinLength)
            .WithMessage($"Tối thiểu {Domain.Coupon.Coupon.CodeMinLength} ký tự")
            .Must(value => string.IsNullOrWhiteSpace(value) || value.Trim().All(IsAllowedCodeCharacter))
            .WithMessage("Chỉ gồm chữ, số, gạch ngang hoặc gạch dưới, không dấu");
        validator.RuleFor(discountPercent)
            .InclusiveBetween(Domain.Coupon.Coupon.DiscountPercentMin, Domain.Coupon.Coupon.DiscountPercentMax)
            .WithMessage($"Từ {Domain.Coupon.Coupon.DiscountPercentMin} đến {Domain.Coupon.Coupon.DiscountPercentMax}");
        validator.RuleFor(expiresAt)
            .NotNull().WithMessage("Không được để trống");
        validator.RuleFor(courseIds)
            .Must(ids => ids is { Count: > 0 })
            .When(command => !appliesToAllCourses(command))
            .WithMessage("Chọn ít nhất 1 Khóa học");
    }

    private static bool IsAllowedCodeCharacter(char character) =>
        character is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-' or '_';
}
