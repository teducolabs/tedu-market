using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Options;

namespace TeduMarket.Infrastructure.Video;

/// <summary>Chạy ffmpeg thật: truyền từng tham số qua <see cref="ProcessStartInfo.ArgumentList"/>, quá hạn thì giết cả cây tiến trình.</summary>
public sealed class ProcessFfmpegRunner(IOptions<VideoEncodingOptions> options) : IFfmpegRunner
{
    private const int _maxErrorLength = 4000;

    public async Task<FfmpegResult> RunAsync(IReadOnlyList<string> arguments, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo(options.Value.FfmpegPath)
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            RedirectStandardInput = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = new Process { StartInfo = startInfo };
        var error = new StringBuilder();
        process.ErrorDataReceived += (_, args) => AppendTail(error, args.Data);
        process.OutputDataReceived += (_, _) => { };
        process.Start();
        process.StandardInput.Close();
        process.BeginErrorReadLine();
        process.BeginOutputReadLine();

        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);
        try
        {
            await process.WaitForExitAsync(timeoutSource.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync(CancellationToken.None);
            cancellationToken.ThrowIfCancellationRequested();
            return new FfmpegResult(-1, TimedOut: true, Tail(error));
        }

        // Chờ luồng đọc stderr đóng hẳn để không mất dòng lỗi cuối.
        await process.WaitForExitAsync(CancellationToken.None);
        return new FfmpegResult(process.ExitCode, TimedOut: false, Tail(error));
    }

    private static void AppendTail(StringBuilder buffer, string? line)
    {
        if (line is null)
        {
            return;
        }

        lock (buffer)
        {
            buffer.AppendLine(line);
            if (buffer.Length > _maxErrorLength * 2)
            {
                buffer.Remove(0, buffer.Length - _maxErrorLength);
            }
        }
    }

    private static string Tail(StringBuilder buffer)
    {
        lock (buffer)
        {
            return buffer.Length > _maxErrorLength ? buffer.ToString(buffer.Length - _maxErrorLength, _maxErrorLength) : buffer.ToString();
        }
    }
}
