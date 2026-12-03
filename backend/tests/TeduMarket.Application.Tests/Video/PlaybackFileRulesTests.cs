using TeduMarket.Application.Video;

namespace TeduMarket.Application.Tests.Video;

[Trait("Category", "Unit")]
public sealed class PlaybackFileRulesTests
{
    [Theory]
    [InlineData("playlist.m3u8", "application/vnd.apple.mpegurl")]
    [InlineData("segment00000.ts", "video/mp2t")]
    [InlineData("segment12345.ts", "video/mp2t")]
    [InlineData("key.bin", "application/octet-stream")]
    public void FindContentType_AllowedFile_ReturnsContentType(string fileName, string expected)
    {
        // Arrange

        // Act
        var contentType = PlaybackFileRules.FindContentType(fileName);

        // Assert
        Assert.Equal(expected, contentType);
    }

    [Theory]
    [InlineData("")]
    [InlineData("key.info")]
    [InlineData("Playlist.m3u8")]
    [InlineData("segment.ts")]
    [InlineData("segmentabc.ts")]
    [InlineData("segment00001.ts.bak")]
    [InlineData("segment-1.ts")]
    [InlineData("segment00000000001.ts")]
    [InlineData("../playlist.m3u8")]
    [InlineData("a/segment00001.ts")]
    [InlineData("sources")]
    public void FindContentType_FileOutsideAllowList_ReturnsNull(string fileName)
    {
        // Arrange

        // Act
        var contentType = PlaybackFileRules.FindContentType(fileName);

        // Assert
        Assert.Null(contentType);
    }

    [Fact]
    public void PlaylistUrl_Token_PutsTokenBeforePlaylistFileName()
    {
        // Arrange

        // Act
        var url = PlaybackFileRules.PlaylistUrl("abc");

        // Assert
        Assert.Equal("/api/v1/video-playback/abc/playlist.m3u8", url);
    }
}
