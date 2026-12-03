using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Identity;
using TeduMarket.Application.Tests.Course;
using TeduMarket.Application.Tests.Enrollment;
using TeduMarket.Application.Video;
using TeduMarket.Application.Video.Queries.CreateLessonPlayback;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Course;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Tests.Video;

[Trait("Category", "Unit")]
public sealed class CreateLessonPlaybackQueryHandlerTests
{
    private const string _sourceFileName = "0123456789abcdef0123456789abcdef.mp4";
    private const string _directoryName = "0123456789abcdef0123456789abcdef";

    private static readonly DateTimeOffset _expiresAt = new(2026, 12, 3, 4, 0, 0, TimeSpan.Zero);

    private readonly LessonScenario _scenario = new();
    private readonly FakeEnrollmentReader _enrollments = new();
    private readonly FakePlaybackTokenService _tokens = new(_expiresAt);

    private Guid LessonId => _scenario.Lessons[0].LessonId;

    private CreateLessonPlaybackQuery Query => new(_scenario.Course.CourseId, LessonId);

    private CreateLessonPlaybackQueryHandler Handler(
        string? role,
        bool owner = false,
        string status = "Ready",
        bool hasVideo = true,
        bool isGuest = false) =>
        new(
            new PlaybackUser(role, isGuest ? null : Guid.NewGuid()),
            _scenario.ProfileReaderFor(owner),
            _scenario.Courses,
            _scenario.LessonRepository,
            _scenario.Versions,
            _enrollments,
            new FakeVideoReader(null, hasVideo ? new VideoSourceDto(status, _sourceFileName) : null),
            _tokens);

    /// <summary>Duyệt khóa: chụp snapshot các Bài học hiện có (Bài học đầu có thể là xem thử) rồi đăng khóa; <paramref name="isHiddenAfterwards"/> đưa khóa về Chờ duyệt (khóa học) như khi Admin sửa khóa Đã đăng.</summary>
    private void Approve(bool firstLessonIsPreview, bool isHiddenAfterwards = false)
    {
        _scenario.Lessons[0].SetPreview(firstLessonIsPreview, _scenario.Now);
        _scenario.Versions = new FakeLastApprovedVersionRepository(LastApprovedVersion.Capture(_scenario.Course, _scenario.Lessons, _scenario.Now));
        _scenario.Course.Submit(_scenario.Lessons.Count, publishedDirectly: false, _scenario.Now);
        _scenario.Course.Approve(_scenario.Now);
        if (isHiddenAfterwards)
        {
            _scenario.Course.ReturnToPendingApproval(_scenario.Now);
        }
    }

    [Fact]
    public async Task Handle_AdminWithReadyVideo_ReturnsPlaylistUrlWithTokenAsync()
    {
        // Arrange
        var handler = Handler(RoleNames.Admin);

        // Act
        var dto = await handler.Handle(Query, CancellationToken.None);

        // Assert
        Assert.Equal($"/api/v1/video-playback/token-{_directoryName}/playlist.m3u8", dto.PlaylistUrl);
        Assert.Equal(_expiresAt, dto.ExpiresAt);
        Assert.Equal([_directoryName], _tokens.Issued);
    }

    [Fact]
    public async Task Handle_OwnerInstructorBeforeAnyApproval_ReturnsPlaylistUrlAsync()
    {
        // Arrange
        var handler = Handler(RoleNames.Instructor, owner: true);

        // Act
        var dto = await handler.Handle(Query, CancellationToken.None);

        // Assert
        Assert.Contains("playlist.m3u8", dto.PlaylistUrl, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Handle_EnrolledStudentOnPublishedCourse_ReturnsPlaylistUrlAsync()
    {
        // Arrange
        Approve(firstLessonIsPreview: false);
        _enrollments.CoursesWithEnrollment.Add(_scenario.Course.CourseId);
        var handler = Handler(RoleNames.Student);

        // Act
        var dto = await handler.Handle(Query, CancellationToken.None);

        // Assert
        Assert.Contains(_directoryName, dto.PlaylistUrl, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Handle_EnrolledStudentOnHiddenCourse_StillReturnsPlaylistUrlAsync()
    {
        // Arrange
        Approve(firstLessonIsPreview: false, isHiddenAfterwards: true);
        _enrollments.CoursesWithEnrollment.Add(_scenario.Course.CourseId);
        var handler = Handler(RoleNames.Student);

        // Act
        var dto = await handler.Handle(Query, CancellationToken.None);

        // Assert
        Assert.Contains(_directoryName, dto.PlaylistUrl, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Handle_GuestOnPreviewLessonOfPublishedCourse_ReturnsPlaylistUrlAsync()
    {
        // Arrange
        Approve(firstLessonIsPreview: true);
        var handler = Handler(role: null, isGuest: true);

        // Act
        var dto = await handler.Handle(Query, CancellationToken.None);

        // Assert
        Assert.Contains(_directoryName, dto.PlaylistUrl, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Handle_StudentWithoutEnrollmentOnPreviewLesson_ReturnsPlaylistUrlAsync()
    {
        // Arrange
        Approve(firstLessonIsPreview: true);
        var handler = Handler(RoleNames.Student);

        // Act
        var dto = await handler.Handle(Query, CancellationToken.None);

        // Assert
        Assert.Contains(_directoryName, dto.PlaylistUrl, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Handle_GuestOnPreviewLessonOfHiddenCourse_ThrowsForbiddenAsync()
    {
        // Arrange
        Approve(firstLessonIsPreview: true, isHiddenAfterwards: true);
        var handler = Handler(role: null, isGuest: true);

        // Act
        async Task Act() => await handler.Handle(Query, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(Act);
        Assert.Empty(_tokens.Issued);
    }

    [Fact]
    public async Task Handle_GuestOnNonPreviewLesson_ThrowsForbiddenAsync()
    {
        // Arrange
        Approve(firstLessonIsPreview: false);
        var handler = Handler(role: null, isGuest: true);

        // Act
        async Task Act() => await handler.Handle(Query, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(Act);
        Assert.Empty(_tokens.Issued);
    }

    [Fact]
    public async Task Handle_StudentWithoutEnrollmentOnNonPreviewLesson_ThrowsForbiddenAsync()
    {
        // Arrange
        Approve(firstLessonIsPreview: false);
        var handler = Handler(RoleNames.Student);

        // Act
        async Task Act() => await handler.Handle(Query, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(Act);
    }

    [Fact]
    public async Task Handle_InstructorOfOtherCourseWithoutEnrollment_ThrowsForbiddenAsync()
    {
        // Arrange
        Approve(firstLessonIsPreview: false);
        var handler = Handler(RoleNames.Instructor, owner: false);

        // Act
        async Task Act() => await handler.Handle(Query, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(Act);
    }

    [Fact]
    public async Task Handle_EnrolledStudentOnLessonAddedAfterApproval_ThrowsNotFoundAsync()
    {
        // Arrange
        Approve(firstLessonIsPreview: false);
        var newLesson = Lesson.Create(_scenario.Course.CourseId, "Bài mới", 4, _scenario.Now);
        _scenario.LessonRepository.Add(newLesson);
        _enrollments.CoursesWithEnrollment.Add(_scenario.Course.CourseId);
        var handler = Handler(RoleNames.Student);

        // Act
        async Task Act() => await handler.Handle(new CreateLessonPlaybackQuery(_scenario.Course.CourseId, newLesson.LessonId), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(Act);
    }

    [Fact]
    public async Task Handle_StudentOnCourseNeverApproved_ThrowsNotFoundAsync()
    {
        // Arrange
        _enrollments.CoursesWithEnrollment.Add(_scenario.Course.CourseId);
        var handler = Handler(RoleNames.Student);

        // Act
        async Task Act() => await handler.Handle(Query, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(Act);
    }

    [Fact]
    public async Task Handle_LessonOfAnotherCourse_ThrowsNotFoundAsync()
    {
        // Arrange
        var handler = Handler(RoleNames.Admin);

        // Act
        async Task Act() => await handler.Handle(new CreateLessonPlaybackQuery(_scenario.Course.CourseId, Guid.NewGuid()), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(Act);
    }

    [Fact]
    public async Task Handle_LessonWithoutVideo_ThrowsNotFoundAsync()
    {
        // Arrange
        var handler = Handler(RoleNames.Admin, hasVideo: false);

        // Act
        async Task Act() => await handler.Handle(Query, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(Act);
    }

    [Theory]
    [InlineData("Processing")]
    [InlineData("Failed")]
    public async Task Handle_VideoNotReady_ThrowsVideoNotReadyAsync(string status)
    {
        // Arrange
        var handler = Handler(RoleNames.Admin, status: status);

        // Act
        async Task Act() => await handler.Handle(Query, CancellationToken.None);

        // Assert
        var exception = await Assert.ThrowsAsync<DomainException>(Act);
        Assert.Equal("VIDEO_NOT_READY", exception.ErrorCode);
    }

    private sealed class PlaybackUser(string? role, Guid? userId) : ICurrentUser
    {
        public Guid? UserId { get; } = userId;

        public bool IsInRole(string roleName) => role is not null && roleName == role;
    }
}
