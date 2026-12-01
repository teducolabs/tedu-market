using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TeduMarket.Application.Video;

namespace TeduMarket.Infrastructure.Video;

/// <summary>Lưu file mp4 gốc vào thư mục Video trên đĩa (FR-35); tên file do hệ thống sinh nên không thể thoát khỏi thư mục.</summary>
public sealed partial class FileVideoStorage(IOptions<VideoStorageOptions> options, ILogger<FileVideoStorage> logger) : IVideoStorage
{
    public Stream OpenSourceWrite(string sourceFileName)
    {
        var path = SourcePath(sourceFileName);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        return new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize: 81920, FileOptions.Asynchronous);
    }

    public Task DeleteSourceAsync(string sourceFileName, CancellationToken cancellationToken)
    {
        var path = SourcePath(sourceFileName);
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

    private string SourcePath(string sourceFileName)
    {
        if (sourceFileName != Path.GetFileName(sourceFileName))
        {
            throw new ArgumentException("Tên file Video không hợp lệ", nameof(sourceFileName));
        }

        var settings = options.Value;
        return Path.GetFullPath(Path.Combine(settings.RootPath, settings.SourceDirectory, sourceFileName));
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Không xóa được file Video gốc {SourceFileName}")]
    private partial void LogDeleteFailed(Exception exception, string sourceFileName);
}
