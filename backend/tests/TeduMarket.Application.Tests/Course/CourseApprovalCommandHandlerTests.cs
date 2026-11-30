using Microsoft.Extensions.Time.Testing;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Course.Commands.ApproveCourse;
using TeduMarket.Application.Course.Commands.RejectCourse;
using TeduMarket.Application.Course.Commands.ResubmitCourse;
using TeduMarket.Application.Course.Commands.SubmitCourse;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Course;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Tests.Course;

[Trait("Category", "Unit")]
public sealed class CourseApprovalCommandHandlerTests
{
    private readonly LessonScenario _scenario = new();
    private readonly FakeTimeProvider _time = new();

    private SubmitCourseCommandHandler SubmitHandler(string role, bool owner = true, FakeLessonRepository? lessons = null) =>
        new(new FakeCategoryCurrentUser(role), _scenario.ProfileReaderFor(owner), _scenario.Courses, lessons ?? _scenario.LessonRepository, _scenario.VersioningFor(role),
            _scenario.UnitOfWork, new FakeThumbnailStorage(), _time);

    private ResubmitCourseCommandHandler ResubmitHandler(string role, bool owner = true) =>
        new(new FakeCategoryCurrentUser(role), _scenario.ProfileReaderFor(owner), _scenario.Courses, _scenario.LessonRepository,
            _scenario.UnitOfWork, new FakeThumbnailStorage(), _time);

    private ApproveCourseCommandHandler ApproveHandler(string role) =>
        new(new FakeCategoryCurrentUser(role), _scenario.Courses, _scenario.VersioningFor(role), _scenario.UnitOfWork, new FakeThumbnailStorage(), _time);

    private readonly FakeCourseRejectionRepository _rejections = new();

    private RejectCourseCommandHandler RejectHandler(string role) =>
        new(new FakeCategoryCurrentUser(role), _scenario.Courses, _rejections, _scenario.UnitOfWork, new FakeThumbnailStorage(), _time);

    private Guid CourseId => _scenario.Course.CourseId;

    [Fact]
    public async Task Submit_OwnerInstructor_MovesToPendingApprovalAndSavesOnceAsync()
    {
        // Act
        var dto = await SubmitHandler(RoleNames.Instructor).Handle(new SubmitCourseCommand(CourseId), CancellationToken.None);

        // Assert
        Assert.Equal("PendingApproval", dto.Status);
        Assert.Equal(CourseStatus.PendingApproval, _scenario.Course.Status);
        Assert.Equal(1, _scenario.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task Submit_Admin_PublishesDirectlyAsync()
    {
        // Act
        var dto = await SubmitHandler(RoleNames.Admin, owner: false).Handle(new SubmitCourseCommand(CourseId), CancellationToken.None);

        // Assert
        Assert.Equal("Published", dto.Status);
    }

    [Fact]
    public async Task Submit_CourseWithoutLesson_ThrowsAndSavesNothingAsync()
    {
        // Arrange
        var handler = SubmitHandler(RoleNames.Instructor, lessons: new FakeLessonRepository());

        // Act
        var act = async () => await handler.Handle(new SubmitCourseCommand(CourseId), CancellationToken.None);

        // Assert
        var error = await Assert.ThrowsAsync<DomainException>(act);
        Assert.Equal("COURSE_HAS_NO_LESSON", error.ErrorCode);
        Assert.Equal(CourseStatus.Draft, _scenario.Course.Status);
        Assert.Equal(0, _scenario.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task Submit_InstructorOfOtherCourse_ThrowsForbiddenAsync()
    {
        // Act
        var act = async () => await SubmitHandler(RoleNames.Instructor, owner: false).Handle(new SubmitCourseCommand(CourseId), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(act);
        Assert.Equal(CourseStatus.Draft, _scenario.Course.Status);
    }

    [Fact]
    public async Task Resubmit_OwnerOfRejectedCourse_MovesToPendingApprovalAsync()
    {
        // Arrange
        _scenario.Course.Submit(3, false, _time.GetUtcNow());
        _scenario.Course.Reject("Thiếu nội dung", _time.GetUtcNow());

        // Act
        var dto = await ResubmitHandler(RoleNames.Instructor).Handle(new ResubmitCourseCommand(CourseId), CancellationToken.None);

        // Assert
        Assert.Equal("PendingApproval", dto.Status);
        Assert.Null(dto.RejectionReason);
        Assert.Equal(1, _scenario.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task Resubmit_InstructorOfOtherCourse_ThrowsForbiddenAsync()
    {
        // Arrange
        _scenario.Course.Submit(3, false, _time.GetUtcNow());
        _scenario.Course.Reject("Thiếu nội dung", _time.GetUtcNow());

        // Act
        var act = async () => await ResubmitHandler(RoleNames.Instructor, owner: false).Handle(new ResubmitCourseCommand(CourseId), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(act);
        Assert.Equal(CourseStatus.Rejected, _scenario.Course.Status);
    }

    [Fact]
    public async Task Approve_AdminOnPendingCourse_PublishesAsync()
    {
        // Arrange
        _scenario.Course.Submit(3, false, _time.GetUtcNow());

        // Act
        var dto = await ApproveHandler(RoleNames.Admin).Handle(new ApproveCourseCommand(CourseId), CancellationToken.None);

        // Assert
        Assert.Equal("Published", dto.Status);
        Assert.Equal(1, _scenario.UnitOfWork.SaveCount);
    }

    [Theory]
    [InlineData(RoleNames.Instructor)]
    [InlineData(RoleNames.Student)]
    public async Task Approve_NonAdmin_ThrowsForbiddenAsync(string role)
    {
        // Arrange
        _scenario.Course.Submit(3, false, _time.GetUtcNow());

        // Act
        var act = async () => await ApproveHandler(role).Handle(new ApproveCourseCommand(CourseId), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(act);
        Assert.Equal(CourseStatus.PendingApproval, _scenario.Course.Status);
    }

    [Fact]
    public async Task Reject_AdminWithReason_RejectsAndExposesReasonAsync()
    {
        // Arrange
        _scenario.Course.Submit(3, false, _time.GetUtcNow());

        // Act
        var dto = await RejectHandler(RoleNames.Admin).Handle(new RejectCourseCommand(CourseId, "Thiếu nội dung"), CancellationToken.None);

        // Assert
        Assert.Equal("Rejected", dto.Status);
        Assert.Equal("Thiếu nội dung", dto.RejectionReason);
        Assert.Equal(1, _scenario.UnitOfWork.SaveCount);
        var entry = Assert.Single(_rejections.Added);
        Assert.Equal(CourseId, entry.CourseId);
        Assert.Equal("Thiếu nội dung", entry.RejectionReason);
    }

    [Fact]
    public async Task Reject_Instructor_ThrowsForbiddenAsync()
    {
        // Arrange
        _scenario.Course.Submit(3, false, _time.GetUtcNow());

        // Act
        var act = async () => await RejectHandler(RoleNames.Instructor).Handle(new RejectCourseCommand(CourseId, "x"), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(act);
        Assert.Equal(CourseStatus.PendingApproval, _scenario.Course.Status);
        Assert.Empty(_rejections.Added);
    }

    [Fact]
    public async Task Approve_UnknownCourse_ThrowsNotFoundAsync()
    {
        // Arrange
        var handler = new ApproveCourseCommandHandler(
            new FakeCategoryCurrentUser(RoleNames.Admin), new FakeCourseRepository(), _scenario.VersioningFor(RoleNames.Admin), _scenario.UnitOfWork, new FakeThumbnailStorage(), _time);

        // Act
        var act = async () => await handler.Handle(new ApproveCourseCommand(Guid.NewGuid()), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);
    }
}
