using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace TeduMarket.Infrastructure.Order;

/// <summary>Quét Đơn quá hạn mỗi <see cref="OrderExpirationOptions.PollingInterval"/> (30 giây).</summary>
public sealed partial class OrderExpirationBackgroundService(
    OrderExpirationProcessor processor,
    IOptions<OrderExpirationOptions> options,
    ILogger<OrderExpirationBackgroundService> logger) : BackgroundService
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
            await ScanAsync(stoppingToken);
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

    // Lỗi hạ tầng (mất kết nối DB...) không được làm chết worker: ghi log rồi quét lại ở chu kỳ sau.
#pragma warning disable CA1031
    private async Task ScanAsync(CancellationToken stoppingToken)
    {
        try
        {
            var result = await processor.ProcessAsync(stoppingToken);
            if (result.Expired > 0 || result.Cancelled > 0)
            {
                LogScanned(result.Expired, result.Cancelled);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogScanFailed(exception);
        }
    }
#pragma warning restore CA1031

    [LoggerMessage(Level = LogLevel.Information, Message = "Quét Đơn quá hạn: {Expired} Hết hạn, {Cancelled} Đã hủy")]
    private partial void LogScanned(int expired, int cancelled);

    [LoggerMessage(Level = LogLevel.Error, Message = "Vòng quét Đơn quá hạn lỗi, thử lại ở chu kỳ sau")]
    private partial void LogScanFailed(Exception exception);
}
