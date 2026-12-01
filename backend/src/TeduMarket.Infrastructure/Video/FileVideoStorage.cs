using Microsoft.Extensions.Logging;
using TeduMarket.Application.Video;

namespace TeduMarket.Infrastructure.Video;

/// <summary>Lưu file mp4 gốc và kết quả HLS vào thư mục Video trên đĩa (FR-35); tên file do hệ thống sinh nên không thể thoát khỏi thư mục.</summary>
public sealed partial class FileVideoStorage(VideoFilePaths paths, ILogger<FileVideoStorage> logger) : IVideoStorage
{
    public Stream OpenSourceWrite(string sourceFileName)
    {
        var path = paths.Source(sourceFileName);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        return new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize: 81920, FileOptions.Asynchronous);
    }

    public Task DeleteSourceAsync(string sourceFileName, CancellationToken cancellationToken)
    {
        var path = paths.Source(sourceFileName);
        try
        {
            File.Delete(path);
        }
        catch (IOException exception)
        {
            LogDeleteFailed(exception, sourceFileName);
        }
        catch (UnauthorizedAccessException exception)
        {
            LogDeleteFailed(exception, sourceFileName);
        }

        return Task.CompletedTask;
    }

    public Task DeleteEncodedAsync(string sourceFileName, CancellationToken cancellationToken)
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
            LogDeleteFailed(exception, sourceFileName);
        }
        catch (UnauthorizedAccessException exception)
        {
            LogDeleteFailed(exception, sourceFileName);
        }

        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Không xóa được file Video {SourceFileName}")]
    private partial void LogDeleteFailed(Exception exception, string sourceFileName);
}
