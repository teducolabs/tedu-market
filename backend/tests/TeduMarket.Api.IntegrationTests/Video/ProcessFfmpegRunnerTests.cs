using Microsoft.Extensions.Options;
using TeduMarket.Infrastructure.Video;

namespace TeduMarket.Api.IntegrationTests.Video;

/// <summary>Chạy tiến trình thật qua <see cref="ProcessFfmpegRunner"/> (dùng <c>sh</c> thay ffmpeg): mã thoát, timeout và truyền tham số không qua shell (T39).</summary>
[Trait("Category", "Integration")]
public sealed class ProcessFfmpegRunnerTests
{
    private static ProcessFfmpegRunner CreateRunner() =>
        new(Options.Create(new VideoEncodingOptions { FfmpegPath = "sh" }));

    [Fact]
    public async Task Run_ProcessExitsWithCode_ReturnsExitCodeAndErrorOutputAsync()
    {
        // Arrange
        var runner = CreateRunner();

        // Act
        var result = await runner.RunAsync(["-c", "echo loi-giai-ma 1>&2; exit 3"], TimeSpan.FromSeconds(30), CancellationToken.None);

        // Assert
        Assert.Equal(3, result.ExitCode);
        Assert.False(result.TimedOut);
        Assert.Contains("loi-giai-ma", result.ErrorOutput, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_ProcessExceedsTimeout_KillsItAndReportsTimedOutAsync()
    {
        // Arrange
        var runner = CreateRunner();

        // Act
        var result = await runner.RunAsync(["-c", "sleep 60"], TimeSpan.FromMilliseconds(300), CancellationToken.None);

        // Assert
        Assert.True(result.TimedOut);
    }

    [Fact]
    public async Task Run_ArgumentContainsShellMetacharacters_PassesItLiterallyAsync()
    {
        // Arrange
        var runner = CreateRunner();
        var outputPath = Path.Combine(Path.GetTempPath(), $"tedu-arg-{Guid.NewGuid():N}");

        // Act
        var result = await runner.RunAsync(["-c", "printf '%s' \"$0\" > \"$1\"", "a b; echo hacked $(id)", outputPath], TimeSpan.FromSeconds(30), CancellationToken.None);

        // Assert
        try
        {
            Assert.Equal(0, result.ExitCode);
            Assert.Equal("a b; echo hacked $(id)", await File.ReadAllTextAsync(outputPath));
        }
        finally
        {
            File.Delete(outputPath);
        }
    }

    [Fact]
    public async Task Run_ExecutableMissing_ThrowsAsync()
    {
        // Arrange
        var runner = new ProcessFfmpegRunner(Options.Create(new VideoEncodingOptions { FfmpegPath = $"khong-co-{Guid.NewGuid():N}" }));

        // Act
        var act = () => runner.RunAsync(["-version"], TimeSpan.FromSeconds(5), CancellationToken.None);

        // Assert
        await Assert.ThrowsAnyAsync<System.ComponentModel.Win32Exception>(act);
    }
}
