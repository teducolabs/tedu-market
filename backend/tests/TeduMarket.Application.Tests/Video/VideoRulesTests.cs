using TeduMarket.Application.Video;

namespace TeduMarket.Application.Tests.Video;

[Trait("Category", "Unit")]
public sealed class VideoRulesTests
{
    [Theory]
    [InlineData("bai-1.mp4", true)]
    [InlineData("BAI-1.MP4", true)]
    [InlineData("bai-1.mov", false)]
    [InlineData("bai-1.mp4.exe", false)]
    [InlineData("mp4", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void HasMp4Extension_FileName_MatchesOnlyMp4(string? fileName, bool expected)
    {
        // Arrange / Act / Assert
        Assert.Equal(expected, VideoRules.HasMp4Extension(fileName));
    }

    [Fact]
    public void HasMp4Signature_FtypBox_ReturnsTrue()
    {
        // Arrange
        byte[] header = [0, 0, 0, 0x20, (byte)'f', (byte)'t', (byte)'y', (byte)'p'];

        // Act / Assert
        Assert.True(VideoRules.HasMp4Signature(header));
    }

    [Fact]
    public void HasMp4Signature_ExeBytes_ReturnsFalse()
    {
        // Arrange
        byte[] header = [(byte)'M', (byte)'Z', 0x90, 0, 3, 0, 0, 0];

        // Act / Assert
        Assert.False(VideoRules.HasMp4Signature(header));
    }

    [Fact]
    public void HasMp4Signature_TooShort_ReturnsFalse()
    {
        // Arrange / Act / Assert
        Assert.False(VideoRules.HasMp4Signature([0, 0, 0, 0x20, (byte)'f']));
    }

    [Fact]
    public void NewSourceFileName_Called_ReturnsGuidMp4NotRepeated()
    {
        // Arrange / Act
        var first = VideoRules.NewSourceFileName();
        var second = VideoRules.NewSourceFileName();

        // Assert
        Assert.EndsWith(".mp4", first, StringComparison.Ordinal);
        Assert.True(Guid.TryParseExact(first[..^4], "N", out _));
        Assert.NotEqual(first, second);
    }
}
