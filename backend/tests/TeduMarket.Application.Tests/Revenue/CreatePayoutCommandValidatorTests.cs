using TeduMarket.Application.Revenue.Commands.CreatePayout;

namespace TeduMarket.Application.Tests.Revenue;

[Trait("Category", "Unit")]
public sealed class CreatePayoutCommandValidatorTests
{
    private readonly CreatePayoutCommandValidator _validator = new();

    [Fact]
    public void Validate_PositiveWholeAmount_IsValid()
    {
        // Act
        var result = _validator.Validate(new CreatePayoutCommand(Guid.NewGuid(), 1_200_000));

        // Assert
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(null, "Cần nhập số tiền")]
    [InlineData(0.0, "Số tiền phải là số nguyên dương")]
    [InlineData(-1.0, "Số tiền phải là số nguyên dương")]
    [InlineData(10.5, "Số tiền phải là số nguyên dương")]
    public void Validate_BadAmount_ReportsMessage(double? amount, string message)
    {
        // Act
        var result = _validator.Validate(new CreatePayoutCommand(Guid.NewGuid(), (decimal?)amount));

        // Assert
        Assert.Equal(message, Assert.Single(result.Errors).ErrorMessage);
    }

    [Fact]
    public void Validate_EmptyInstructorProfileId_Reports()
    {
        // Act
        var result = _validator.Validate(new CreatePayoutCommand(Guid.Empty, 1_000));

        // Assert
        Assert.Equal("Cần chọn Instructor", Assert.Single(result.Errors).ErrorMessage);
    }
}
