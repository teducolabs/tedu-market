using TeduMarket.Domain.Common;
using TeduMarket.Domain.Video;

namespace TeduMarket.Domain.Tests;

[Trait("Category", "Unit")]
public sealed class VideoErrorReportTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 3, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_ValidInput_KeepsStudentLessonAndTime()
    {
        // Arrange
        var studentId = Guid.NewGuid();
        var lessonId = Guid.NewGuid();

        // Act
        var report = VideoErrorReport.Create(studentId, lessonId, _now);

        // Assert
        Assert.NotEqual(Guid.Empty, report.VideoErrorReportId);
        Assert.Equal(studentId, report.StudentId);
        Assert.Equal(lessonId, report.LessonId);
        Assert.Equal(_now, report.CreatedAt);
    }

    [Fact]
    public void Create_EmptyStudentId_Throws()
    {
        // Arrange / Act
        var exception = Assert.Throws<DomainException>(() => VideoErrorReport.Create(Guid.Empty, Guid.NewGuid(), _now));

        // Assert
        Assert.Equal("INVALID_VIDEO_ERROR_REPORT", exception.ErrorCode);
    }

    [Fact]
    public void Create_EmptyLessonId_Throws()
    {
        // Arrange / Act
        var exception = Assert.Throws<DomainException>(() => VideoErrorReport.Create(Guid.NewGuid(), Guid.Empty, _now));

        // Assert
        Assert.Equal("INVALID_VIDEO_ERROR_REPORT", exception.ErrorCode);
    }
}
