using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Video;
using TeduMarket.Application.Video.Queries.GetPlaybackFile;

namespace TeduMarket.Application.Tests.Video;

[Trait("Category", "Unit")]
public sealed class GetPlaybackFileQueryHandlerTests
{
    private static readonly PlaybackFileLocation _location = new("/video-data/hls/thu-muc-hls/playlist.m3u8", "/protected-video/hls/thu-muc-hls/playlist.m3u8");

    private static GetPlaybackFileQueryHandler Handler(FakePlaybackFileLocator locator) =>
        new(new FakePlaybackTokenService(DateTimeOffset.UnixEpoch), locator);

    [Fact]
    public async Task Handle_ValidTokenAndPlaylist_ReturnsLocationWithPlaylistContentTypeAsync()
    {
        // Arrange
        var locator = new FakePlaybackFileLocator(_location);

        // Act
        var file = await Handler(locator).Handle(new GetPlaybackFileQuery(FakePlaybackTokenService.ValidToken, "playlist.m3u8"), CancellationToken.None);

        // Assert
        Assert.Equal(_location.PhysicalPath, file.PhysicalPath);
        Assert.Equal(_location.AccelRedirectPath, file.AccelRedirectPath);
        Assert.Equal("application/vnd.apple.mpegurl", file.ContentType);
        Assert.False(file.IsKey);
        Assert.Equal((FakePlaybackTokenService.DirectoryName, "playlist.m3u8"), locator.Requested);
    }

    [Fact]
    public async Task Handle_ValidTokenAndKey_FlagsFileAsKeyAsync()
    {
        // Arrange
        var locator = new FakePlaybackFileLocator(_location);

        // Act
        var file = await Handler(locator).Handle(new GetPlaybackFileQuery(FakePlaybackTokenService.ValidToken, "key.bin"), CancellationToken.None);

        // Assert
        Assert.True(file.IsKey);
    }

    [Fact]
    public async Task Handle_InvalidToken_ThrowsForbiddenWithoutTouchingDiskAsync()
    {
        // Arrange
        var locator = new FakePlaybackFileLocator(_location);
        var handler = Handler(locator);

        // Act
        async Task Act() => await handler.Handle(new GetPlaybackFileQuery("token-gia", "playlist.m3u8"), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(Act);
        Assert.Null(locator.Requested);
    }

    [Theory]
    [InlineData("key.info")]
    [InlineData("../key.bin")]
    [InlineData("..%2fplaylist.m3u8")]
    [InlineData("secret.json")]
    [InlineData("segment.ts")]
    [InlineData("segment1a.ts")]
    public async Task Handle_FileNotInAllowList_ThrowsNotFoundWithoutTouchingDiskAsync(string fileName)
    {
        // Arrange
        var locator = new FakePlaybackFileLocator(_location);
        var handler = Handler(locator);

        // Act
        async Task Act() => await handler.Handle(new GetPlaybackFileQuery(FakePlaybackTokenService.ValidToken, fileName), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(Act);
        Assert.Null(locator.Requested);
    }

    [Fact]
    public async Task Handle_FileMissingOnDisk_ThrowsNotFoundAsync()
    {
        // Arrange
        var handler = Handler(new FakePlaybackFileLocator(null));

        // Act
        async Task Act() => await handler.Handle(new GetPlaybackFileQuery(FakePlaybackTokenService.ValidToken, "segment00001.ts"), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(Act);
    }
}
