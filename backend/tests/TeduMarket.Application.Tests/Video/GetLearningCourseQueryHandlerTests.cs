using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Identity;
using TeduMarket.Application.Tests.Course;
using TeduMarket.Application.Tests.Enrollment;
using TeduMarket.Application.Video.Queries.GetLearningCourse;
using TeduMarket.Domain.Course;
using TeduMarket.Domain.Video;

namespace TeduMarket.Application.Tests.Video;

[Trait("Category", "Unit")]
public sealed class GetLearningCourseQueryHandlerTests
{
    private readonly LessonScenario _scenario = new();
    private readonly FakeEnrollmentReader _enrollments = new();
    private readonly FakeVideoErrorReportReader _reports = new(new FakeVideoErrorReportRepository());
    private readonly Guid _studentId = Guid.NewGuid();

    private GetLearningCourseQuery Query => new(_scenario.Course.CourseId);

    private GetLearningCourseQueryHandler Handler(bool isGuest = false, IReadOnlyDictionary<Guid, string>? statuses = null) =>
        new(
            new LearnerUser(isGuest ? null : _studentId),
            _scenario.Courses,
            _scenario.Versions,
            _enrollments,
            new FakeVideoReader(null, statuses: statuses),
            _reports);

    private void Approve(bool isHiddenAfterwards = false)
    {
        _scenario.Lessons[0].SetPreview(true, _scenario.Now);
        _scenario.Versions = new FakeLastApprovedVersionRepository(LastApprovedVersion.Capture(_scenario.Course, _scenario.Lessons, _scenario.Now));
        _scenario.Course.Submit(_scenario.Lessons.Count, publishedDirectly: false, _scenario.Now);
        _scenario.Course.Approve(_scenario.Now);
        if (isHiddenAfterwards)
        {
            _scenario.Course.ReturnToPendingApproval(_scenario.Now);
        }
    }

    [Fact]
    public async Task Handle_EnrolledStudent_ReturnsLessonsInOrderWithVideoStatusAsync()
    {
        // Arrange
        Approve();
        _enrollments.CoursesWithEnrollment.Add(_scenario.Course.CourseId);
        var statuses = new Dictionary<Guid, string> { [_scenario.Lessons[0].LessonId] = "Failed", [_scenario.Lessons[1].LessonId] = "Processing" };

        // Act
        var dto = await Handler(statuses: statuses).Handle(Query, CancellationToken.None);

        // Assert
        Assert.True(dto.HasEnrollment);
        Assert.Equal(_scenario.Lessons.Count, dto.Lessons.Count);
        Assert.Equal([1, 2, 3], dto.Lessons.Select(lesson => lesson.LessonOrder));
        Assert.Equal("Failed", dto.Lessons[0].VideoProcessingStatus);
        Assert.Equal("Processing", dto.Lessons[1].VideoProcessingStatus);
        Assert.Null(dto.Lessons[2].VideoProcessingStatus);
        Assert.True(dto.Lessons[0].IsPreview);
    }

    [Fact]
    public async Task Handle_EnrolledStudentWhoReportedFailedVideo_MarksOnlyThatLessonAsReportedAsync()
    {
        // Arrange
        Approve();
        _enrollments.CoursesWithEnrollment.Add(_scenario.Course.CourseId);
        var failedIds = _scenario.Lessons.Take(2).Select(lesson => lesson.LessonId).ToList();
        var statuses = failedIds.ToDictionary(id => id, _ => "Failed");
        _reports.Existing.Add(VideoErrorReport.Create(_studentId, failedIds[0], _scenario.Now));

        // Act
        var dto = await Handler(statuses: statuses).Handle(Query, CancellationToken.None);

        // Assert
        Assert.True(dto.Lessons[0].HasReportedVideoError);
        Assert.False(dto.Lessons[1].HasReportedVideoError);
    }

    [Fact]
    public async Task Handle_ReportOfAnotherStudent_IsNotMarkedAsReportedAsync()
    {
        // Arrange
        Approve();
        _enrollments.CoursesWithEnrollment.Add(_scenario.Course.CourseId);
        var lessonId = _scenario.Lessons[0].LessonId;
        _reports.Existing.Add(VideoErrorReport.Create(Guid.NewGuid(), lessonId, _scenario.Now));

        // Act
        var dto = await Handler(statuses: new Dictionary<Guid, string> { [lessonId] = "Failed" }).Handle(Query, CancellationToken.None);

        // Assert
        Assert.False(dto.Lessons[0].HasReportedVideoError);
    }

    [Fact]
    public async Task Handle_EnrolledStudentOnHiddenCourse_StillReturnsLessonsAsync()
    {
        // Arrange
        Approve(isHiddenAfterwards: true);
        _enrollments.CoursesWithEnrollment.Add(_scenario.Course.CourseId);

        // Act
        var dto = await Handler().Handle(Query, CancellationToken.None);

        // Assert
        Assert.True(dto.HasEnrollment);
        Assert.NotEmpty(dto.Lessons);
    }

    [Fact]
    public async Task Handle_GuestOnPublishedCourse_ReturnsLessonsWithoutEnrollmentAsync()
    {
        // Arrange
        Approve();

        // Act
        var dto = await Handler(isGuest: true).Handle(Query, CancellationToken.None);

        // Assert
        Assert.False(dto.HasEnrollment);
        Assert.NotEmpty(dto.Lessons);
    }

    [Fact]
    public async Task Handle_StudentWithoutEnrollmentOnHiddenCourse_ThrowsNotFoundAsync()
    {
        // Arrange
        Approve(isHiddenAfterwards: true);

        // Act
        async Task Act() => await Handler().Handle(Query, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(Act);
    }

    [Fact]
    public async Task Handle_CourseNeverApproved_ThrowsNotFoundAsync()
    {
        // Arrange
        _enrollments.CoursesWithEnrollment.Add(_scenario.Course.CourseId);

        // Act
        async Task Act() => await Handler().Handle(Query, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(Act);
    }

    private sealed class LearnerUser(Guid? userId) : ICurrentUser
    {
        public Guid? UserId { get; } = userId;

        public bool IsInRole(string roleName) => false;
    }
}
