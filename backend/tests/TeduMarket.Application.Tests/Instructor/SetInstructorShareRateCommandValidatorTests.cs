using TeduMarket.Application.Instructor.Commands.SetInstructorShareRate;

namespace TeduMarket.Application.Tests.Instructor;

[Trait("Category", "Unit")]
public sealed class SetInstructorShareRateCommandValidatorTests
{
    private readonly SetInstructorShareRateCommandValidator _validator = new();

    [Theory]
    [InlineData(0)]
    [InlineData(70)]
    [InlineData(100)]
    public void Validate_RateInRange_IsValid(int shareRate)
    {
        // Arrange
        var command = new SetInstructorShareRateCommand(Guid.NewGuid(), shareRate);

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    [InlineData(null)]
    public void Validate_RateMissingOrOutOfRange_ReportsShareRateError(int? shareRate)
    {
        // Arrange
        var command = new SetInstructorShareRateCommand(Guid.NewGuid(), shareRate);

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(SetInstructorShareRateCommand.ShareRate));
    }

    [Fact]
    public void Validate_EmptyProfileId_ReportsError()
    {
        // Arrange
        var command = new SetInstructorShareRateCommand(Guid.Empty, 50);

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(SetInstructorShareRateCommand.InstructorProfileId));
    }
}
