using Microsoft.Extensions.Time.Testing;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Tests.Course;
using TeduMarket.Application.Video;
using TeduMarket.Application.Video.Commands.UploadVideo;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Identity;
using TeduMarket.Domain.Video;
using VideoAggregate = TeduMarket.Domain.Video.Video;

namespace TeduMarket.Application.Tests.Video;

[Trait("Category", "Unit")]
public sealed class UploadVideoCommandHandlerTests
{
    private static readonly byte[] _mp4Header = [0, 0, 0, 0x20, (byte)'f', (byte)'t', (byte)'y', (byte)'p'];

    private readonly LessonScenario _scenario = new();
    private readonly FakeVideoStorage _storage = new();
    private readonly FakeTimeProvider _time = new();

    private Guid LessonId => _scenario.Lessons[0].LessonId;

    private UploadVideoCommandHandler Handler(string role, bool owner = true, FakeVideoRepository? videos = null, IUnitOfWork? unitOfWork = null) =>
        new(
            new FakeCategoryCurrentUser(role),
            _scenario.ProfileReaderFor(owner),
            _scenario.Courses,
            _scenario.LessonRepository,
            videos ?? new FakeVideoRepository(),
            _storage,
            unitOfWork ?? _scenario.UnitOfWork,
            _time);

    private UploadVideoCommand Command(Stream content, Guid? lessonId = null) =>
        new(_scenario.Course.CourseId, lessonId ?? LessonId, "bai-1.mp4", null, content);

    private static MemoryStream Mp4(int extraBytes) => new([.. _mp4Header, .. new byte[extraBytes]]);

    [Fact]
    public async Task Upload_ValidMp4_StoresFileUnderGuidNameAndCreatesProcessingVideoAsync()
    {
        // Arrange
        var videos = new FakeVideoRepository();
        var handler = Handler(RoleNames.Instructor, videos: videos);

        // Act
        var dto = await handler.Handle(Command(Mp4(1000)), CancellationToken.None);

        // Assert
        var video = Assert.Single(videos.Added);
        Assert.Equal("Processing", dto.VideoProcessingStatus);
        Assert.Equal(LessonId, dto.LessonId);
        Assert.Equal(1008, dto.SizeBytes);
        Assert.Equal(video.SourceFileName, Assert.Single(_storage.Written).Key);
        Assert.Equal(1008, _storage.Written[video.SourceFileName].WrittenLength);
        Assert.NotEqual("bai-1.mp4", video.SourceFileName);
        Assert.Equal(1, _scenario.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task Upload_NotMp4Content_ThrowsDomainExceptionAndStoresNothingAsync()
    {
        // Arrange
        var handler = Handler(RoleNames.Instructor);
        using var content = new MemoryStream([(byte)'M', (byte)'Z', 0x90, 0, 3, 0, 0, 0, 0, 0]);

        // Act
        async Task Act() => await handler.Handle(Command(content), CancellationToken.None);

        // Assert
        var exception = await Assert.ThrowsAsync<DomainException>(Act);
        Assert.Equal("INVALID_VIDEO_FILE", exception.ErrorCode);
        Assert.Empty(_storage.Written);
        Assert.Equal(0, _scenario.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task Upload_EmptyContent_ThrowsDomainExceptionAsync()
    {
        // Arrange
        var handler = Handler(RoleNames.Instructor);
        using var content = new MemoryStream();

        // Act
        async Task Act() => await handler.Handle(Command(content), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<DomainException>(Act);
    }

    [Fact]
    public async Task Upload_ExactlyOneGigabyte_IsAcceptedAsync()
    {
        // Arrange
        var handler = Handler(RoleNames.Admin);
        await using var content = new EndlessMp4Stream(VideoRules.MaxSizeBytes);

        // Act
        var dto = await handler.Handle(Command(content), CancellationToken.None);

        // Assert
        Assert.Equal(VideoRules.MaxSizeBytes, dto.SizeBytes);
    }

    [Fact]
    public async Task Upload_OneByteOverOneGigabyte_ThrowsTooLargeAndRemovesPartialFileAsync()
    {
        // Arrange
        var handler = Handler(RoleNames.Admin);
        await using var content = new EndlessMp4Stream(VideoRules.MaxSizeBytes + 1);

        // Act
        async Task Act() => await handler.Handle(Command(content), CancellationToken.None);

        // Assert
        var exception = await Assert.ThrowsAsync<DomainException>(Act);
        Assert.Equal("VIDEO_TOO_LARGE", exception.ErrorCode);
        Assert.Empty(_storage.Written);
        Assert.Single(_storage.Deleted);
        Assert.Equal(0, _scenario.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task Upload_LessonAlreadyHasVideo_ReplacesItAndDeletesOldFileAsync()
    {
        // Arrange
        var old = VideoAggregate.Create(LessonId, "cu.mp4", 10, _time.GetUtcNow());
        var videos = new FakeVideoRepository(old);
        var handler = Handler(RoleNames.Instructor, videos: videos);

        // Act
        var dto = await handler.Handle(Command(Mp4(100)), CancellationToken.None);

        // Assert
        Assert.Empty(videos.Added);
        Assert.Equal(old.VideoId, dto.VideoId);
        Assert.NotEqual("cu.mp4", old.SourceFileName);
        Assert.Equal(VideoProcessingStatus.Processing, old.VideoProcessingStatus);
        Assert.Equal(["cu.mp4"], _storage.Deleted);
        Assert.Equal(["cu.mp4"], _storage.DeletedEncoded);
    }

    [Fact]
    public async Task Upload_SaveFails_RemovesNewFileAndKeepsOldOneAsync()
    {
        // Arrange
        var old = VideoAggregate.Create(LessonId, "cu.mp4", 10, _time.GetUtcNow());
        var handler = Handler(RoleNames.Instructor, videos: new FakeVideoRepository(old), unitOfWork: new ThrowingUnitOfWork());

        // Act
        async Task Act() => await handler.Handle(Command(Mp4(100)), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<InvalidOperationException>(Act);
        Assert.Empty(_storage.Written);
        Assert.DoesNotContain("cu.mp4", _storage.Deleted);
    }

    [Fact]
    public async Task Upload_InstructorOfOtherCourse_ThrowsForbiddenAsync()
    {
        // Arrange
        var handler = Handler(RoleNames.Instructor, owner: false);

        // Act
        async Task Act() => await handler.Handle(Command(Mp4(10)), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(Act);
        Assert.Empty(_storage.Written);
    }

    [Fact]
    public async Task Upload_StudentRole_ThrowsForbiddenAsync()
    {
        // Arrange
        var handler = Handler(RoleNames.Student);

        // Act
        async Task Act() => await handler.Handle(Command(Mp4(10)), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(Act);
    }

    [Fact]
    public async Task Upload_LessonOfAnotherCourse_ThrowsNotFoundAsync()
    {
        // Arrange
        var handler = Handler(RoleNames.Instructor);

        // Act
        async Task Act() => await handler.Handle(Command(Mp4(10), lessonId: Guid.NewGuid()), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(Act);
    }
}
