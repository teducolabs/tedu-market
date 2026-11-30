using TeduMarket.Domain.Common;
using TeduMarket.Domain.Course;

namespace TeduMarket.Domain.Tests;

[Trait("Category", "Unit")]
public sealed class CourseRejectionTests
{
    private static readonly DateTimeOffset _now = new(2026, 11, 30, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_ValidInput_TrimsReasonAndKeepsAuthorAndTime()
    {
        // Arrange
        var courseId = Guid.NewGuid();
        var adminId = Guid.NewGuid();

        // Act
        var rejection = CourseRejection.Create(courseId, "  Thiếu nội dung ", adminId, _now);

        // Assert
        Assert.Equal(courseId, rejection.CourseId);
        Assert.Equal("Thiếu nội dung", rejection.RejectionReason);
        Assert.Equal(adminId, rejection.RejectedByUserId);
        Assert.Equal(_now, rejection.RejectedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Create_BlankReason_Throws(string? reason)
    {
        // Act
        var act = () => CourseRejection.Create(Guid.NewGuid(), reason, Guid.NewGuid(), _now);

        // Assert
        Assert.Equal("INVALID_COURSE_REJECTION", Assert.Throws<DomainException>(act).ErrorCode);
    }

    [Fact]
    public void Create_EmptyAuthor_Throws()
    {
        // Act
        var act = () => CourseRejection.Create(Guid.NewGuid(), "Lý do", Guid.Empty, _now);

        // Assert
        Assert.Equal("INVALID_COURSE_REJECTION", Assert.Throws<DomainException>(act).ErrorCode);
    }
}
