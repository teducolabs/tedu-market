using TeduMarket.Domain.Common;
using TeduMarket.Domain.Course;
using CourseAggregate = TeduMarket.Domain.Course.Course;

namespace TeduMarket.Domain.Tests;

[Trait("Category", "Unit")]
public sealed class LastApprovedVersionTests
{
    private static readonly DateTimeOffset _now = new(2026, 11, 30, 0, 0, 0, TimeSpan.Zero);

    private static CourseAggregate NewCourse(string title = "Tên") =>
        CourseAggregate.Create(Guid.NewGuid(), Guid.NewGuid(), title, "ten", "Mô tả", 150000m, _now);

    [Fact]
    public void Capture_Course_StoresInfoAndLessonsInOrder()
    {
        // Arrange
        var course = NewCourse();
        var second = Lesson.Create(course.CourseId, "Bài 2", 2, _now);
        var first = Lesson.Create(course.CourseId, "Bài 1", 1, _now);
        first.SetPreview(true, _now);

        // Act
        var version = LastApprovedVersion.Capture(course, [second, first], _now);

        // Assert
        var snapshot = version.ReadSnapshot();
        Assert.Equal(course.CourseId, version.CourseId);
        Assert.Equal(_now, version.ApprovedAt);
        Assert.Equal("Tên", snapshot.Title);
        Assert.Equal("ten", snapshot.Slug);
        Assert.Equal("Mô tả", snapshot.Description);
        Assert.Equal(150000m, snapshot.Price);
        Assert.Equal(course.CategoryId, snapshot.CategoryId);
        Assert.Equal(["Bài 1", "Bài 2"], snapshot.Lessons.Select(lesson => lesson.LessonTitle));
        Assert.True(snapshot.Lessons[0].IsPreview);
        Assert.False(snapshot.Lessons[1].IsPreview);
    }

    [Fact]
    public void Capture_ThenCourseChanges_SnapshotKeepsApprovedContent()
    {
        // Arrange
        var course = NewCourse();
        var version = LastApprovedVersion.Capture(course, [], _now);

        // Act
        course.Update(course.CategoryId, "Tên mới", null, 1m, _now.AddMinutes(1));

        // Assert
        Assert.Equal("Tên", version.ReadSnapshot().Title);
    }

    [Fact]
    public void Replace_SameCourse_OverwritesSnapshotAndApprovedAt()
    {
        // Arrange
        var course = NewCourse();
        var version = LastApprovedVersion.Capture(course, [], _now);
        course.Update(course.CategoryId, "Tên mới", null, 1m, _now);

        // Act
        version.Replace(course, [Lesson.Create(course.CourseId, "Bài 1", 1, _now)], _now.AddHours(1));

        // Assert
        var snapshot = version.ReadSnapshot();
        Assert.Equal("Tên mới", snapshot.Title);
        Assert.Single(snapshot.Lessons);
        Assert.Equal(_now.AddHours(1), version.ApprovedAt);
    }

    [Fact]
    public void Replace_OtherCourse_ThrowsDomainException()
    {
        // Arrange
        var version = LastApprovedVersion.Capture(NewCourse(), [], _now);

        // Act
        var act = () => version.Replace(NewCourse(), [], _now);

        // Assert
        Assert.Equal("INVALID_LAST_APPROVED_VERSION", Assert.Throws<DomainException>(act).ErrorCode);
    }

    [Fact]
    public void ReturnToPendingApproval_PublishedCourse_MovesToPendingApproval()
    {
        // Arrange
        var course = NewCourse();
        course.Submit(1, publishedDirectly: true, _now);

        // Act
        course.ReturnToPendingApproval(_now.AddMinutes(1));

        // Assert
        Assert.Equal(CourseStatus.PendingApproval, course.Status);
        Assert.Equal(_now.AddMinutes(1), course.UpdatedAt);
    }

    [Theory]
    [InlineData(CourseStatus.Draft)]
    [InlineData(CourseStatus.PendingApproval)]
    public void ReturnToPendingApproval_NotPublished_ThrowsInvalidStatus(CourseStatus status)
    {
        // Arrange
        var course = NewCourse();
        if (status == CourseStatus.PendingApproval)
        {
            course.Submit(1, publishedDirectly: false, _now);
        }

        // Act
        var act = () => course.ReturnToPendingApproval(_now);

        // Assert
        Assert.Equal("INVALID_COURSE_STATUS", Assert.Throws<DomainException>(act).ErrorCode);
        Assert.Equal(status, course.Status);
    }
}
