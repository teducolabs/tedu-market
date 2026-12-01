namespace TeduMarket.Infrastructure.Video;

/// <summary>Biên ngoài: chạy một tiến trình ffmpeg bằng danh sách tham số (không qua shell) và có timeout (FR-35).</summary>
public interface IFfmpegRunner
{
    Task<FfmpegResult> RunAsync(IReadOnlyList<string> arguments, TimeSpan timeout, CancellationToken cancellationToken);
}

/// <summary>Kết quả một lần chạy ffmpeg; <see cref="ErrorOutput"/> chỉ để ghi log, không trả ra API.</summary>
public sealed record FfmpegResult(int ExitCode, bool TimedOut, string ErrorOutput);
