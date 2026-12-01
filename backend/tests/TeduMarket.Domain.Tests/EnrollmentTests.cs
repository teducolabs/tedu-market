using TeduMarket.Domain.Common;
using EnrollmentAggregate = TeduMarket.Domain.Enrollment.Enrollment;

namespace TeduMarket.Domain.Tests;

[Trait("Category", "Unit")]
public sealed class EnrollmentTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_ValidInput_KeepsStudentCourseAndTime()
    {
        // Arrange
        var studentId = Guid.NewGuid();
        var courseId = Guid.NewGuid();

        // Act
        var enrollment = EnrollmentAggregate.Create(studentId, courseId, _now);

        // Assert
        Assert.NotEqual(Guid.Empty, enrollment.EnrollmentId);
        Assert.Equal(studentId, enrollment.StudentId);
        Assert.Equal(courseId, enrollment.CourseId);
        Assert.Equal(_now, enrollment.EnrolledAt);
    }

    [Fact]
    public void Create_EmptyStudent_ThrowsDomainException()
    {
        // Arrange / Act
        void Act() => EnrollmentAggregate.Create(Guid.Empty, Guid.NewGuid(), _now);

        // Assert
        Assert.Equal("INVALID_ENROLLMENT", Assert.Throws<DomainException>(Act).ErrorCode);
    }

    [Fact]
    public void Create_EmptyCourse_ThrowsDomainException()
    {
        // Arrange / Act
        void Act() => EnrollmentAggregate.Create(Guid.NewGuid(), Guid.Empty, _now);

        // Assert
        Assert.Equal("INVALID_ENROLLMENT", Assert.Throws<DomainException>(Act).ErrorCode);
    }
}
