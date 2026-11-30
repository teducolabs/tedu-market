using TeduMarket.Domain.Common;
using TeduMarket.Domain.Course;
using CourseAggregate = TeduMarket.Domain.Course.Course;

namespace TeduMarket.Domain.Tests;

[Trait("Category", "Unit")]
public sealed class CourseApprovalTests
{
    private static readonly DateTimeOffset _now = new(2026, 11, 30, 0, 0, 0, TimeSpan.Zero);

    private static CourseAggregate NewCourse() => CourseAggregate.Create(Guid.NewGuid(), Guid.NewGuid(), "Tên", "slug", null, 0m, _now);

    private static CourseAggregate PendingCourse()
    {
        var course = NewCourse();
        course.Submit(1, false, _now);
        return course;
    }

    private static CourseAggregate RejectedCourse()
    {
        var course = PendingCourse();
        course.Reject("Thiếu nội dung", _now);
        return course;
    }

    [Fact]
    public void Submit_InstructorWithLesson_MovesDraftToPendingApproval()
    {
        // Arrange
        var course = NewCourse();

        // Act
        course.Submit(1, false, _now.AddMinutes(1));

        // Assert
        Assert.Equal(CourseStatus.PendingApproval, course.Status);
        Assert.Equal(_now.AddMinutes(1), course.UpdatedAt);
    }

    [Fact]
    public void Submit_AdminWithLesson_PublishesWithoutApproval()
    {
        // Arrange
        var course = NewCourse();

        // Act
        course.Submit(2, true, _now);

        // Assert
        Assert.Equal(CourseStatus.Published, course.Status);
    }

    [Fact]
    public void Submit_WithoutLesson_ThrowsAndStaysDraft()
    {
        // Arrange
        var course = NewCourse();

        // Act
        var act = () => course.Submit(0, false, _now);

        // Assert
        Assert.Equal("COURSE_HAS_NO_LESSON", Assert.Throws<DomainException>(act).ErrorCode);
        Assert.Equal(CourseStatus.Draft, course.Status);
    }

    [Fact]
    public void Submit_AlreadyPending_ThrowsInvalidStatus()
    {
        // Arrange
        var course = PendingCourse();

        // Act
        var act = () => course.Submit(1, false, _now);

        // Assert
        Assert.Equal("INVALID_COURSE_STATUS", Assert.Throws<DomainException>(act).ErrorCode);
    }

    [Fact]
    public void Approve_PendingCourse_Publishes()
    {
        // Arrange
        var course = PendingCourse();

        // Act
        course.Approve(_now);

        // Assert
        Assert.Equal(CourseStatus.Published, course.Status);
    }

    [Fact]
    public void Approve_DraftCourse_ThrowsInvalidStatus()
    {
        // Arrange
        var course = NewCourse();

        // Act
        var act = () => course.Approve(_now);

        // Assert
        Assert.Equal("INVALID_COURSE_STATUS", Assert.Throws<DomainException>(act).ErrorCode);
        Assert.Equal(CourseStatus.Draft, course.Status);
    }

    [Fact]
    public void Reject_PendingCourseWithReason_StoresTrimmedReason()
    {
        // Arrange
        var course = PendingCourse();

        // Act
        course.Reject("  Thiếu nội dung  ", _now);

        // Assert
        Assert.Equal(CourseStatus.Rejected, course.Status);
        Assert.Equal("Thiếu nội dung", course.RejectionReason);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Reject_BlankReason_ThrowsAndStaysPending(string? reason)
    {
        // Arrange
        var course = PendingCourse();

        // Act
        var act = () => course.Reject(reason, _now);

        // Assert
        Assert.Equal("INVALID_COURSE", Assert.Throws<DomainException>(act).ErrorCode);
        Assert.Equal(CourseStatus.PendingApproval, course.Status);
        Assert.Null(course.RejectionReason);
    }

    [Fact]
    public void Reject_ReasonTooLong_Throws()
    {
        // Arrange
        var course = PendingCourse();

        // Act
        var act = () => course.Reject(new string('a', CourseAggregate.RejectionReasonMaxLength + 1), _now);

        // Assert
        Assert.Equal("INVALID_COURSE", Assert.Throws<DomainException>(act).ErrorCode);
    }

    [Fact]
    public void Resubmit_RejectedCourse_MovesToPendingAndClearsReason()
    {
        // Arrange
        var course = RejectedCourse();

        // Act
        course.Resubmit(1, _now);

        // Assert
        Assert.Equal(CourseStatus.PendingApproval, course.Status);
        Assert.Null(course.RejectionReason);
    }

    [Fact]
    public void Resubmit_DraftCourse_ThrowsInvalidStatus()
    {
        // Arrange
        var course = NewCourse();

        // Act
        var act = () => course.Resubmit(1, _now);

        // Assert
        Assert.Equal("INVALID_COURSE_STATUS", Assert.Throws<DomainException>(act).ErrorCode);
    }

    [Fact]
    public void Resubmit_WithoutLesson_ThrowsAndStaysRejected()
    {
        // Arrange
        var course = RejectedCourse();

        // Act
        var act = () => course.Resubmit(0, _now);

        // Assert
        Assert.Equal("COURSE_HAS_NO_LESSON", Assert.Throws<DomainException>(act).ErrorCode);
        Assert.Equal(CourseStatus.Rejected, course.Status);
    }
}
