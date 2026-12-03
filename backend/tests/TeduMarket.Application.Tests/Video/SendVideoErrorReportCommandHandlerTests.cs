using Microsoft.Extensions.Time.Testing;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Identity;
using TeduMarket.Application.Tests.Course;
using TeduMarket.Application.Tests.Enrollment;
using TeduMarket.Application.Video;
using TeduMarket.Application.Video.Commands.SendVideoErrorReport;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Tests.Video;

[Trait("Category", "Unit")]
public sealed class SendVideoErrorReportCommandHandlerTests
{
    private readonly LessonScenario _scenario = new();
    private readonly FakeEnrollmentReader _enrollments = new();
    private readonly FakeVideoErrorReportRepository _repository = new();
    private readonly FakeVideoErrorReportReader _reader;
    private readonly Guid _studentId = Guid.NewGuid();

    public SendVideoErrorReportCommandHandlerTests() => _reader = new FakeVideoErrorReportReader(_repository);

    private Guid LessonId => _scenario.Lessons[0].LessonId;

    private SendVideoErrorReportCommand Command => new(_scenario.Course.CourseId, LessonId);

    private SendVideoErrorReportCommandHandler Handler(string? role = RoleNames.Student, string? status = "Failed", bool enrolled = true)
    {
        if (enrolled)
        {
            _enrollments.CoursesWithEnrollment.Add(_scenario.Course.CourseId);
        }

        return new SendVideoErrorReportCommandHandler(
            new ReportUser(role, _studentId),
            _scenario.LessonRepository,
            _enrollments,
            new FakeVideoReader(null, status is null ? null : new VideoSourceDto(status, "0123456789abcdef0123456789abcdef.mp4")),
            _repository,
            _reader,
            _scenario.UnitOfWork,
            new FakeTimeProvider(_scenario.Now));
    }

    [Fact]
    public async Task Handle_EnrolledStudentOnFailedVideo_AddsReportAndSavesOnceAsync()
    {
        // Arrange
        var handler = Handler();

        // Act
        var dto = await handler.Handle(Command, CancellationToken.None);

        // Assert
        var report = Assert.Single(_repository.Added);
        Assert.Equal(_studentId, report.StudentId);
        Assert.Equal(LessonId, report.LessonId);
        Assert.Equal(_scenario.Now, report.CreatedAt);
        Assert.Equal(report.VideoErrorReportId, dto.VideoErrorReportId);
        Assert.Equal(1, _scenario.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_StudentWithoutEnrollment_ThrowsForbiddenAndAddsNothingAsync()
    {
        // Arrange
        var handler = Handler(enrolled: false);

        // Act / Assert
        await Assert.ThrowsAsync<ForbiddenException>(async () => await handler.Handle(Command, CancellationToken.None));
        Assert.Empty(_repository.Added);
        Assert.Equal(0, _scenario.UnitOfWork.SaveCount);
    }

    [Theory]
    [InlineData(RoleNames.Admin)]
    [InlineData(RoleNames.Instructor)]
    [InlineData(null)]
    public async Task Handle_NotStudent_ThrowsForbiddenAsync(string? role)
    {
        // Arrange
        var handler = Handler(role);

        // Act / Assert
        await Assert.ThrowsAsync<ForbiddenException>(async () => await handler.Handle(Command, CancellationToken.None));
        Assert.Empty(_repository.Added);
    }

    [Fact]
    public async Task Handle_LessonOfAnotherCourse_ThrowsNotFoundAsync()
    {
        // Arrange
        var handler = Handler();

        // Act / Assert
        await Assert.ThrowsAsync<NotFoundException>(async () =>
            await handler.Handle(new SendVideoErrorReportCommand(Guid.NewGuid(), LessonId), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_LessonWithoutVideo_ThrowsNotFoundAsync()
    {
        // Arrange
        var handler = Handler(status: null);

        // Act / Assert
        await Assert.ThrowsAsync<NotFoundException>(async () => await handler.Handle(Command, CancellationToken.None));
    }

    [Theory]
    [InlineData("Ready")]
    [InlineData("Processing")]
    public async Task Handle_VideoNotFailed_ThrowsVideoNotFailedAsync(string status)
    {
        // Arrange
        var handler = Handler(status: status);

        // Act
        var exception = await Assert.ThrowsAsync<DomainException>(async () => await handler.Handle(Command, CancellationToken.None));

        // Assert
        Assert.Equal("VIDEO_NOT_FAILED", exception.ErrorCode);
        Assert.Empty(_repository.Added);
    }

    [Fact]
    public async Task Handle_AlreadyReported_ReturnsExistingWithoutNewReportAsync()
    {
        // Arrange
        var existing = Domain.Video.VideoErrorReport.Create(_studentId, LessonId, _scenario.Now.AddHours(-1));
        _reader.Existing.Add(existing);
        var handler = Handler();

        // Act
        var dto = await handler.Handle(Command, CancellationToken.None);

        // Assert
        Assert.Equal(existing.VideoErrorReportId, dto.VideoErrorReportId);
        Assert.Empty(_repository.Added);
        Assert.Equal(0, _scenario.UnitOfWork.SaveCount);
    }

    private sealed class ReportUser(string? role, Guid userId) : ICurrentUser
    {
        public Guid? UserId { get; } = userId;

        public bool IsInRole(string roleName) => role is not null && roleName == role;
    }
}
