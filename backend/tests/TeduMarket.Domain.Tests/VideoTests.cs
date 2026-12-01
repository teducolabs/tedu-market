using TeduMarket.Domain.Common;
using TeduMarket.Domain.Video;
using VideoAggregate = TeduMarket.Domain.Video.Video;

namespace TeduMarket.Domain.Tests;

[Trait("Category", "Unit")]
public sealed class VideoTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly Guid _lessonId = Guid.NewGuid();

    [Fact]
    public void Create_ValidInput_StartsProcessing()
    {
        // Arrange / Act
        var video = VideoAggregate.Create(_lessonId, "a.mp4", 1024, _now);

        // Assert
        Assert.Equal(VideoProcessingStatus.Processing, video.VideoProcessingStatus);
        Assert.Equal(_lessonId, video.LessonId);
        Assert.Equal("a.mp4", video.SourceFileName);
        Assert.Equal(1024, video.SizeBytes);
        Assert.Equal(_now, video.CreatedAt);
        Assert.Null(video.UpdatedAt);
    }

    [Fact]
    public void Create_ExactlyOneGigabyte_IsAccepted()
    {
        // Arrange / Act
        var video = VideoAggregate.Create(_lessonId, "a.mp4", VideoAggregate.MaxSizeBytes, _now);

        // Assert
        Assert.Equal(VideoAggregate.MaxSizeBytes, video.SizeBytes);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(1024L * 1024 * 1024 + 1)]
    public void Create_SizeOutOfRange_ThrowsDomainException(long sizeBytes)
    {
        // Arrange / Act
        void Act() => VideoAggregate.Create(_lessonId, "a.mp4", sizeBytes, _now);

        // Assert
        Assert.Equal("INVALID_VIDEO", Assert.Throws<DomainException>(Act).ErrorCode);
    }

    [Fact]
    public void Create_EmptyLessonOrBlankFileName_ThrowsDomainException()
    {
        // Arrange / Act / Assert
        Assert.Throws<DomainException>(() => VideoAggregate.Create(Guid.Empty, "a.mp4", 1, _now));
        Assert.Throws<DomainException>(() => VideoAggregate.Create(_lessonId, " ", 1, _now));
    }

    [Fact]
    public void Replace_ValidInput_KeepsIdAndBackToProcessing()
    {
        // Arrange
        var video = VideoAggregate.Create(_lessonId, "a.mp4", 1024, _now);
        var later = _now.AddHours(1);

        // Act
        video.Replace("b.mp4", 2048, later);

        // Assert
        Assert.Equal("b.mp4", video.SourceFileName);
        Assert.Equal(2048, video.SizeBytes);
        Assert.Equal(VideoProcessingStatus.Processing, video.VideoProcessingStatus);
        Assert.Equal(later, video.UpdatedAt);
    }
}
