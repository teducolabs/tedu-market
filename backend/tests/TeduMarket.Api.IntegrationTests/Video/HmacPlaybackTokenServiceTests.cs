using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using TeduMarket.Infrastructure.Video;

namespace TeduMarket.Api.IntegrationTests.Video;

[Trait("Category", "Unit")]
public sealed class HmacPlaybackTokenServiceTests
{
    private const string _directoryName = "0123456789abcdef0123456789abcdef";

    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 3, 0, 0, 0, TimeSpan.Zero));

    private HmacPlaybackTokenService Service(string signingKey = "khoa-ky-thu-nghiem", TimeSpan? lifetime = null) =>
        new(Options.Create(new VideoPlaybackOptions { SigningKey = signingKey, TokenLifetime = lifetime ?? TimeSpan.FromHours(1) }), _clock);

    [Fact]
    public void Read_FreshToken_ReturnsDirectoryName()
    {
        // Arrange
        var service = Service();
        var token = service.Issue(_directoryName);

        // Act
        var directoryName = service.ReadEncodedDirectoryName(token.Value);

        // Assert
        Assert.Equal(_directoryName, directoryName);
        Assert.Equal(_clock.GetUtcNow().AddHours(1), token.ExpiresAt);
    }

    [Fact]
    public void Read_TokenAfterExpiry_ReturnsNull()
    {
        // Arrange
        var service = Service();
        var token = service.Issue(_directoryName);
        _clock.Advance(TimeSpan.FromHours(1));

        // Act
        var directoryName = service.ReadEncodedDirectoryName(token.Value);

        // Assert
        Assert.Null(directoryName);
    }

    [Fact]
    public void Read_TokenSignedWithOtherKey_ReturnsNull()
    {
        // Arrange
        var token = Service("khoa-khac").Issue(_directoryName);

        // Act
        var directoryName = Service().ReadEncodedDirectoryName(token.Value);

        // Assert
        Assert.Null(directoryName);
    }

    [Fact]
    public void Read_TokenWithSwappedDirectory_ReturnsNull()
    {
        // Arrange
        var service = Service();
        var other = service.Issue("ffffffffffffffffffffffffffffffff").Value.Split('.');
        var token = service.Issue(_directoryName).Value.Split('.');

        // Act
        var directoryName = service.ReadEncodedDirectoryName($"{other[0]}.{token[1]}");

        // Assert
        Assert.Null(directoryName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("a.b.c")]
    [InlineData("....")]
    [InlineData("!!!.???")]
    public void Read_MalformedToken_ReturnsNull(string token)
    {
        // Arrange
        var service = Service();

        // Act
        var directoryName = service.ReadEncodedDirectoryName(token);

        // Assert
        Assert.Null(directoryName);
    }

    [Fact]
    public void Read_SigningKeyNotConfigured_ReturnsNull()
    {
        // Arrange
        var token = Service().Issue(_directoryName);

        // Act
        var directoryName = Service(signingKey: string.Empty).ReadEncodedDirectoryName(token.Value);

        // Assert
        Assert.Null(directoryName);
    }

    [Fact]
    public void Issue_SigningKeyNotConfigured_Throws()
    {
        // Arrange
        var service = Service(signingKey: string.Empty);

        // Act
        void Act() => service.Issue(_directoryName);

        // Assert
        Assert.Throws<InvalidOperationException>(Act);
    }
}
