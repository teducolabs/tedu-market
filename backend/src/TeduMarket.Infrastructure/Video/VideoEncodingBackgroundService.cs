using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace TeduMarket.Infrastructure.Video;

/// <summary>Thăm dò Video đang xử lý theo chu kỳ và giao cho <see cref="VideoEncodingProcessor"/> (FR-35).</summary>
public sealed partial class VideoEncodingBackgroundService(
    VideoEncodingProcessor processor,
    IOptions<VideoEncodingOptions> options,
    ILogger<VideoEncodingBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            return;
        }

        using var timer = new PeriodicTimer(options.Value.PollingInterval);
        do
        {
            await ProcessSafelyAsync(stoppingToken);
        }
        while (await WaitForNextTickAsync(timer, stoppingToken));
    }

    private static async Task<bool> WaitForNextTickAsync(PeriodicTimer timer, CancellationToken stoppingToken)
    {
        try
        {
            return await timer.WaitForNextTickAsync(stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    // Lỗi hạ tầng (mất kết nối DB...) không được làm chết worker: ghi log rồi thử lại ở chu kỳ sau.
#pragma warning disable CA1031
    private async Task ProcessSafelyAsync(CancellationToken stoppingToken)
    {
        try
        {
            await processor.ProcessPendingAsync(stoppingToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogProcessingFailed(exception);
        }
    }
#pragma warning restore CA1031

    [LoggerMessage(Level = LogLevel.Error, Message = "Vòng mã hóa Video lỗi, thử lại ở chu kỳ sau")]
    private partial void LogProcessingFailed(Exception exception);
}
