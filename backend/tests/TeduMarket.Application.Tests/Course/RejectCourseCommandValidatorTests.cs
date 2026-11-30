using TeduMarket.Application.Course.Commands.RejectCourse;

namespace TeduMarket.Application.Tests.Course;

[Trait("Category", "Unit")]
public sealed class RejectCourseCommandValidatorTests
{
    private readonly RejectCourseCommandValidator _validator = new();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Validate_BlankReason_FailsOnRejectionReason(string? reason)
    {
        // Act
        var result = _validator.Validate(new RejectCourseCommand(Guid.NewGuid(), reason));

        // Assert
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(RejectCourseCommand.RejectionReason));
    }

    [Fact]
    public void Validate_ReasonTooLong_Fails()
    {
        // Act
        var result = _validator.Validate(new RejectCourseCommand(Guid.NewGuid(), new string('a', Domain.Course.Course.RejectionReasonMaxLength + 1)));

        // Assert
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_ReasonGiven_Passes()
    {
        // Act
        var result = _validator.Validate(new RejectCourseCommand(Guid.NewGuid(), "Thiếu nội dung"));

        // Assert
        Assert.True(result.IsValid);
    }
}
