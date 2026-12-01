using TeduMarket.Application.Video.Commands.UploadVideo;

namespace TeduMarket.Application.Tests.Video;

[Trait("Category", "Unit")]
public sealed class UploadVideoCommandValidatorTests
{
    private static readonly Guid _id = Guid.NewGuid();

    private static UploadVideoCommand Command(string? fileName = "bai-1.mp4", long? length = 1024, Guid? courseId = null) =>
        new(courseId ?? _id, _id, fileName, length, Stream.Null);

    [Fact]
    public void Validate_Mp4WithinLimit_ReturnsValid()
    {
        // Arrange / Act
        var result = new UploadVideoCommandValidator().Validate(Command());

        // Assert
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_UnknownLengthChunked_ReturnsValid()
    {
        // Arrange / Act
        var result = new UploadVideoCommandValidator().Validate(Command(length: null));

        // Assert
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("bai-1.avi")]
    [InlineData("bai-1")]
    [InlineData(null)]
    public void Validate_NotMp4Extension_ReturnsErrorOnFileName(string? fileName)
    {
        // Arrange / Act
        var result = new UploadVideoCommandValidator().Validate(Command(fileName));

        // Assert
        Assert.Equal(["FileName"], result.Errors.Select(error => error.PropertyName));
    }

    [Fact]
    public void Validate_LargerThanOneGigabyte_ReturnsErrorOnContentLength()
    {
        // Arrange / Act
        var result = new UploadVideoCommandValidator().Validate(Command(length: 1024L * 1024 * 1024 + 1));

        // Assert
        Assert.Equal(["ContentLength"], result.Errors.Select(error => error.PropertyName));
    }

    [Fact]
    public void Validate_ExactlyOneGigabyte_ReturnsValid()
    {
        // Arrange / Act
        var result = new UploadVideoCommandValidator().Validate(Command(length: 1024L * 1024 * 1024));

        // Assert
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_ZeroLengthAndEmptyCourse_ReturnsErrorOnEachField()
    {
        // Arrange / Act
        var result = new UploadVideoCommandValidator().Validate(Command(length: 0, courseId: Guid.Empty));

        // Assert
        Assert.Equal(["ContentLength", "CourseId"], result.Errors.Select(error => error.PropertyName).Order());
    }
}
