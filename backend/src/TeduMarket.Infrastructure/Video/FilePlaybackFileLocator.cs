using Microsoft.Extensions.Options;
using TeduMarket.Application.Video;

namespace TeduMarket.Infrastructure.Video;

/// <summary>Tìm file HLS trong thư mục Video ngoài wwwroot; có <c>AccelRedirectPrefix</c> thì chỉ định vị trí nội bộ cho Nginx, không thì kiểm tra file có trên đĩa để API tự stream.</summary>
public sealed class FilePlaybackFileLocator(VideoFilePaths paths, IOptions<VideoPlaybackOptions> playbackOptions, IOptions<VideoStorageOptions> storageOptions)
    : IPlaybackFileLocator
{
    public PlaybackFileLocation? Locate(string encodedDirectoryName, string fileName)
    {
        // Tên thư mục đến từ Token phát đã ký, tên file đã qua PlaybackFileRules: cả hai là tên thuần, không có dấu phân cách.
        var physicalPath = paths.EncodedFile(encodedDirectoryName, fileName);

        var prefix = playbackOptions.Value.AccelRedirectPrefix;
        if (!string.IsNullOrEmpty(prefix))
        {
            var accelPath = $"{prefix.TrimEnd('/')}/{storageOptions.Value.EncodedDirectory}/{encodedDirectoryName}/{fileName}";
            return new PlaybackFileLocation(physicalPath, accelPath);
        }

        return File.Exists(physicalPath) ? new PlaybackFileLocation(physicalPath, AccelRedirectPath: null) : null;
    }
}
