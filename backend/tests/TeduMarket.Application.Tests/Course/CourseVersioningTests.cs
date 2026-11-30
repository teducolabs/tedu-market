using Microsoft.Extensions.Time.Testing;
using TeduMarket.Application.Course.Commands.AddLesson;
using TeduMarket.Application.Course.Commands.ApproveCourse;
using TeduMarket.Application.Course.Commands.DeleteLesson;
using TeduMarket.Application.Course.Commands.SetCourseThumbnail;
using TeduMarket.Application.Course.Commands.SubmitCourse;
using TeduMarket.Application.Course.Commands.UpdateLesson;
using TeduMarket.Domain.Course;
using TeduMarket.Domain.Identity;
using CourseAggregate = TeduMarket.Domain.Course.Course;

namespace TeduMarket.Application.Tests.Course;

/// <summary>Bản đã duyệt gần nhất và sửa khóa Đã đăng phải duyệt lại (T30, FR-22, FR-49).</summary>
[Trait("Category", "Unit")]
public sealed class CourseVersioningTests
{
    private readonly LessonScenario _scenario = new();
    private readonly FakeTimeProvider _time = new();

    private CourseAggregate Course => _scenario.Course;

    private void PublishWithSnapshot()
    {
        Course.Submit(_scenario.Lessons.Count, publishedDirectly: true, _scenario.Now);
        _scenario.Versions = new FakeLastApprovedVersionRepository(LastApprovedVersion.Capture(Course, _scenario.Lessons, _scenario.Now));
    }

    private string SnapshotTitle() => _scenario.Versions.Current!.ReadSnapshot().Title;

    private AddLessonCommandHandler AddHandler(string role) =>
        new(new FakeCategoryCurrentUser(role), _scenario.ProfileReaderFor(true), _scenario.Courses, _scenario.LessonRepository,
            _scenario.VersioningFor(role), _scenario.UnitOfWork, _time);

    [Fact]
    public async Task Approve_PendingCourse_CapturesSnapshotInSameSaveAsync()
    {
        // Arrange
        Course.Submit(_scenario.Lessons.Count, publishedDirectly: false, _scenario.Now);
        var handler = new ApproveCourseCommandHandler(
            new FakeCategoryCurrentUser(RoleNames.Admin), _scenario.Courses, _scenario.VersioningFor(RoleNames.Admin), _scenario.UnitOfWork, new FakeThumbnailStorage(), _time);

        // Act
        await handler.Handle(new ApproveCourseCommand(Course.CourseId), CancellationToken.None);

        // Assert
        var snapshot = Assert.Single(_scenario.Versions.Added).ReadSnapshot();
        Assert.Equal("Khóa", snapshot.Title);
        Assert.Equal(3, snapshot.Lessons.Count);
        Assert.Equal(1, _scenario.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task Submit_Admin_CapturesSnapshotAsync()
    {
        // Arrange
        var handler = new SubmitCourseCommandHandler(
            new FakeCategoryCurrentUser(RoleNames.Admin), _scenario.ProfileReaderFor(false), _scenario.Courses, _scenario.LessonRepository,
            _scenario.VersioningFor(RoleNames.Admin), _scenario.UnitOfWork, new FakeThumbnailStorage(), _time);

        // Act
        await handler.Handle(new SubmitCourseCommand(Course.CourseId), CancellationToken.None);

        // Assert
        Assert.Equal(CourseStatus.Published, Course.Status);
        Assert.Single(_scenario.Versions.Added);
    }

    [Fact]
    public async Task Submit_Instructor_DoesNotCaptureSnapshotAsync()
    {
        // Arrange
        var handler = new SubmitCourseCommandHandler(
            new FakeCategoryCurrentUser(RoleNames.Instructor), _scenario.ProfileReaderFor(true), _scenario.Courses, _scenario.LessonRepository,
            _scenario.VersioningFor(RoleNames.Instructor), _scenario.UnitOfWork, new FakeThumbnailStorage(), _time);

        // Act
        await handler.Handle(new SubmitCourseCommand(Course.CourseId), CancellationToken.None);

        // Assert
        Assert.Empty(_scenario.Versions.Added);
    }

    [Fact]
    public async Task AddLesson_InstructorOnPublishedCourse_ReturnsToPendingAndKeepsSnapshotAsync()
    {
        // Arrange
        PublishWithSnapshot();

        // Act
        await AddHandler(RoleNames.Instructor).Handle(new AddLessonCommand(Course.CourseId, "Bài mới"), CancellationToken.None);

        // Assert
        Assert.Equal(CourseStatus.PendingApproval, Course.Status);
        Assert.Equal(3, _scenario.Versions.Current!.ReadSnapshot().Lessons.Count);
    }

    [Fact]
    public async Task AddLesson_AdminOnPublishedCourse_StaysPublishedAndSnapshotIncludesNewLessonAsync()
    {
        // Arrange
        PublishWithSnapshot();

        // Act
        await AddHandler(RoleNames.Admin).Handle(new AddLessonCommand(Course.CourseId, "Bài mới"), CancellationToken.None);

        // Assert
        Assert.Equal(CourseStatus.Published, Course.Status);
        var lessons = _scenario.Versions.Current!.ReadSnapshot().Lessons;
        Assert.Equal(4, lessons.Count);
        Assert.Equal("Bài mới", lessons[^1].LessonTitle);
    }

    [Fact]
    public async Task DeleteLesson_AdminOnPublishedCourse_SnapshotDropsDeletedLessonAsync()
    {
        // Arrange
        PublishWithSnapshot();
        var handler = new DeleteLessonCommandHandler(
            new FakeCategoryCurrentUser(RoleNames.Admin), _scenario.ProfileReaderFor(false), _scenario.Courses, _scenario.LessonRepository,
            _scenario.VersioningFor(RoleNames.Admin), _scenario.UnitOfWork);

        // Act
        await handler.Handle(new DeleteLessonCommand(Course.CourseId, _scenario.Lessons[0].LessonId), CancellationToken.None);

        // Assert
        var lessons = _scenario.Versions.Current!.ReadSnapshot().Lessons;
        Assert.Equal(["Bài 2", "Bài 3"], lessons.Select(lesson => lesson.LessonTitle));
        Assert.Equal([1, 2], lessons.Select(lesson => lesson.LessonOrder));
    }

    [Theory]
    [InlineData(CourseStatus.Draft)]
    [InlineData(CourseStatus.PendingApproval)]
    public async Task UpdateLesson_InstructorOnNotPublishedCourse_KeepsStatusAndCreatesNoSnapshotAsync(CourseStatus status)
    {
        // Arrange
        if (status == CourseStatus.PendingApproval)
        {
            Course.Submit(_scenario.Lessons.Count, publishedDirectly: false, _scenario.Now);
        }

        var handler = new UpdateLessonCommandHandler(
            new FakeCategoryCurrentUser(RoleNames.Instructor), _scenario.ProfileReaderFor(true), _scenario.Courses, _scenario.LessonRepository,
            _scenario.VersioningFor(RoleNames.Instructor), _scenario.UnitOfWork, _time);

        // Act
        await handler.Handle(new UpdateLessonCommand(Course.CourseId, _scenario.Lessons[0].LessonId, "Đổi"), CancellationToken.None);

        // Assert
        Assert.Equal(status, Course.Status);
        Assert.Empty(_scenario.Versions.Added);
    }

    [Fact]
    public async Task SetThumbnail_InstructorReplacesImageStillInSnapshot_KeepsOldObjectAsync()
    {
        // Arrange
        Course.SetThumbnail($"{Course.CourseId}/old.png", _scenario.Now);
        PublishWithSnapshot();
        var storage = new FakeThumbnailStorage();
        var handler = new SetCourseThumbnailCommandHandler(
            new FakeCategoryCurrentUser(RoleNames.Instructor), _scenario.ProfileReaderFor(true), _scenario.Courses, _scenario.VersioningFor(RoleNames.Instructor),
            _scenario.UnitOfWork, storage, _time);

        // Act
        await handler.Handle(new SetCourseThumbnailCommand(Course.CourseId, $"{Course.CourseId}/new.png"), CancellationToken.None);

        // Assert
        Assert.Equal(CourseStatus.PendingApproval, Course.Status);
        Assert.Empty(storage.Deleted);
        Assert.Equal($"{Course.CourseId}/old.png", _scenario.Versions.Current!.ReadSnapshot().ThumbnailKey);
    }

    [Fact]
    public async Task CaptureAsync_CourseAlreadyHasVersion_ReplacesInsteadOfAddingSecondAsync()
    {
        // Arrange
        PublishWithSnapshot();
        Course.Update(Course.CategoryId, "Tên mới", null, 1m, _scenario.Now);

        // Act
        await _scenario.VersioningFor(RoleNames.Admin).CaptureAsync(Course, lessons: null, CancellationToken.None);

        // Assert
        Assert.Empty(_scenario.Versions.Added);
        Assert.Equal("Tên mới", SnapshotTitle());
    }
}
