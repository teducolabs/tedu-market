using System.Globalization;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TeduMarket.Domain.Video;
using TeduMarket.Infrastructure.Persistence;
using VideoAggregate = TeduMarket.Domain.Video.Video;

namespace TeduMarket.Infrastructure.Video;

/// <summary>
/// Mã hóa các Video đang xử lý thành HLS AES-128 bằng ffmpeg (FR-35). Mỗi lượt lấy mọi Video <c>Processing</c> và chạy tối đa
/// <see cref="VideoEncodingOptions.MaxParallelEncodings"/> tiến trình song song. Video lỗi (ffmpeg thoát khác 0, quá hạn, thiếu file)
/// chuyển <c>Failed</c> và không ảnh hưởng Video khác hay API. Chỉ hỗ trợ 1 instance (NFR-12): Video <c>Processing</c> còn lại sau khi
/// process chết được mã hóa lại ở lượt đầu sau khởi động.
/// </summary>
public sealed partial class VideoEncodingProcessor(
    IServiceScopeFactory scopeFactory,
    IFfmpegRunner ffmpeg,
    VideoFilePaths paths,
    TimeProvider clock,
    IOptions<VideoEncodingOptions> options,
    ILogger<VideoEncodingProcessor> logger)
{
    internal const string PlaylistFileName = "playlist.m3u8";
    internal const string KeyFileName = "key.bin";
    internal const string SegmentPattern = "segment%05d.ts";

    private const string _keyInfoFileName = "key.info";
    private const int _keyLengthBytes = 16;

    /// <summary>Mã hóa mọi Video đang xử lý và trả số Video đã lấy (0 nghĩa là hết việc).</summary>
    public async Task<int> ProcessPendingAsync(CancellationToken cancellationToken)
    {
        List<PendingVideo> pending;
        await using (var scope = scopeFactory.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            pending = await dbContext.Set<VideoAggregate>()
                .AsNoTracking()
                .Where(video => video.VideoProcessingStatus == VideoProcessingStatus.Processing)
                .OrderBy(video => video.CreatedAt)
                .Select(video => new PendingVideo(video.VideoId, video.SourceFileName))
                .ToListAsync(cancellationToken);
        }

        await Parallel.ForEachAsync(
            pending,
            new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, options.Value.MaxParallelEncodings), CancellationToken = cancellationToken },
            EncodeAsync);
        return pending.Count;
    }

    // Một Video lỗi (kể cả lỗi bất ngờ như thiếu ffmpeg) không được dừng các Video khác hay làm sập API (conventions §4).
#pragma warning disable CA1031
    private async ValueTask EncodeAsync(PendingVideo video, CancellationToken cancellationToken)
    {
        var succeeded = false;
        try
        {
            succeeded = await RunFfmpegAsync(video, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogEncodingFailed(exception, video.VideoId, video.SourceFileName);
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        var applied = await CompleteAsync(video, succeeded ? VideoProcessingStatus.Ready : VideoProcessingStatus.Failed, cancellationToken);
        if (!succeeded || !applied)
        {
            DeleteEncodedDirectory(video.SourceFileName);
        }
    }
#pragma warning restore CA1031

    private async Task<bool> RunFfmpegAsync(PendingVideo video, CancellationToken cancellationToken)
    {
        var source = paths.Source(video.SourceFileName);
        if (!File.Exists(source))
        {
            LogSourceMissing(video.VideoId, video.SourceFileName);
            return false;
        }

        var outputDirectory = paths.EncodedDirectory(video.SourceFileName);
        if (Directory.Exists(outputDirectory))
        {
            Directory.Delete(outputDirectory, recursive: true);
        }

        Directory.CreateDirectory(outputDirectory);
        var keyPath = Path.Combine(outputDirectory, KeyFileName);
        var keyInfoPath = Path.Combine(outputDirectory, _keyInfoFileName);
        await File.WriteAllBytesAsync(keyPath, RandomNumberGenerator.GetBytes(_keyLengthBytes), cancellationToken);
        // Dòng 1: URI khóa ghi vào playlist (T56 thay bằng URL API phát); dòng 2: đường dẫn file khóa để ffmpeg đọc.
        await File.WriteAllTextAsync(keyInfoPath, $"{KeyFileName}\n{keyPath}\n", cancellationToken);

        var result = await ffmpeg.RunAsync(BuildArguments(source, outputDirectory, keyInfoPath), options.Value.Timeout, cancellationToken);
        File.Delete(keyInfoPath);
        if (result.TimedOut)
        {
            LogEncodingTimedOut(video.VideoId, video.SourceFileName, options.Value.Timeout);
            return false;
        }

        if (result.ExitCode != 0 || !File.Exists(Path.Combine(outputDirectory, PlaylistFileName)))
        {
            LogFfmpegExited(video.VideoId, video.SourceFileName, result.ExitCode, result.ErrorOutput);
            return false;
        }

        return true;
    }

    private List<string> BuildArguments(string source, string outputDirectory, string keyInfoPath)
    {
        var segmentSeconds = options.Value.SegmentSeconds.ToString(CultureInfo.InvariantCulture);
        return
        [
            "-nostdin", "-y", "-i", source,
            "-c:v", "libx264", "-preset", "veryfast", "-c:a", "aac",
            "-force_key_frames", $"expr:gte(t,n_forced*{segmentSeconds})",
            "-f", "hls",
            "-hls_time", segmentSeconds,
            "-hls_playlist_type", "vod",
            "-hls_key_info_file", keyInfoPath,
            "-hls_segment_filename", Path.Combine(outputDirectory, SegmentPattern),
            Path.Combine(outputDirectory, PlaylistFileName),
        ];
    }

    /// <summary>UPDATE có điều kiện: chỉ ghi kết quả khi Video vẫn đang xử lý đúng file gốc đã mã hóa (không đè lên lần tải lại).</summary>
    private async Task<bool> CompleteAsync(PendingVideo video, VideoProcessingStatus status, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = clock.GetUtcNow();
        var updated = await dbContext.Set<VideoAggregate>()
            .Where(row => row.VideoId == video.VideoId
                && row.SourceFileName == video.SourceFileName
                && row.VideoProcessingStatus == VideoProcessingStatus.Processing)
            .ExecuteUpdateAsync(
                set => set.SetProperty(row => row.VideoProcessingStatus, status).SetProperty(row => row.UpdatedAt, now),
                cancellationToken);
        return updated == 1;
    }

    private void DeleteEncodedDirectory(string sourceFileName)
    {
        var directory = paths.EncodedDirectory(sourceFileName);
        try
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
        catch (IOException exception)
        {
            LogCleanupFailed(exception, sourceFileName);
        }
        catch (UnauthorizedAccessException exception)
        {
            LogCleanupFailed(exception, sourceFileName);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Mã hóa Video {VideoId} (file {SourceFileName}) lỗi")]
    private partial void LogEncodingFailed(Exception exception, Guid videoId, string sourceFileName);

    [LoggerMessage(Level = LogLevel.Error, Message = "Video {VideoId} thiếu file gốc {SourceFileName}")]
    private partial void LogSourceMissing(Guid videoId, string sourceFileName);

    [LoggerMessage(Level = LogLevel.Error, Message = "ffmpeg mã hóa Video {VideoId} (file {SourceFileName}) quá hạn {Timeout}")]
    private partial void LogEncodingTimedOut(Guid videoId, string sourceFileName, TimeSpan timeout);

    [LoggerMessage(Level = LogLevel.Error, Message = "ffmpeg mã hóa Video {VideoId} (file {SourceFileName}) thoát mã {ExitCode}: {ErrorOutput}")]
    private partial void LogFfmpegExited(Guid videoId, string sourceFileName, int exitCode, string errorOutput);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Không dọn được thư mục HLS của file {SourceFileName}")]
    private partial void LogCleanupFailed(Exception exception, string sourceFileName);

    private sealed record PendingVideo(Guid VideoId, string SourceFileName);
}
