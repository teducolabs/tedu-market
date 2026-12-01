using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Tests.Course;
using TeduMarket.Application.Video;
using TeduMarket.Application.Video.Queries.GetLessonVideo;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Tests.Video;

[Trait("Category", "Unit")]
public sealed class GetLessonVideoQueryHandlerTests
{
    private readonly LessonScenario _scenario = new();

    private GetLessonVideoQueryHandler Handler(string role, VideoDto? video, bool owner = true) =>
        new(new FakeCategoryCurrentUser(role), _scenario.ProfileReaderFor(owner), _scenario.Courses, _scenario.LessonRepository, new FakeVideoReader(video));

    private GetLessonVideoQuery Query => new(_scenario.Course.CourseId, _scenario.Lessons[0].LessonId);

    [Fact]
    public async Task Get_OwnerWithVideo_ReturnsStatusAsync()
    {
        // Arrange
        var video = new VideoDto(Guid.NewGuid(), _scenario.Lessons[0].LessonId, "Processing", 10);

        // Act
        var dto = await Handler(RoleNames.Instructor, video).Handle(Query, CancellationToken.None);

        // Assert
        Assert.Equal(video, dto);
    }

    [Fact]
    public async Task Get_LessonWithoutVideo_ThrowsNotFoundAsync()
    {
        // Arrange
        var handler = Handler(RoleNames.Instructor, null);

        // Act
        async Task Act() => await handler.Handle(Query, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(Act);
    }

    [Fact]
    public async Task Get_InstructorOfOtherCourse_ThrowsForbiddenAsync()
    {
        // Arrange
        var handler = Handler(RoleNames.Instructor, new VideoDto(Guid.NewGuid(), Guid.NewGuid(), "Ready", 1), owner: false);

        // Act
        async Task Act() => await handler.Handle(Query, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(Act);
    }
}
