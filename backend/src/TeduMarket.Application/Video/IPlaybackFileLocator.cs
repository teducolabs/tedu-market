namespace TeduMarket.Application.Video;

/// <summary>Tìm file HLS đã mã hóa trên đĩa và cách phục vụ nó: Nginx qua X-Accel-Redirect (production) hoặc API tự stream (dev).</summary>
public interface IPlaybackFileLocator
{
    /// <summary>
    /// Vị trí file <paramref name="fileName"/> trong thư mục HLS <paramref name="encodedDirectoryName"/> (cả hai đã kiểm tra tên thuần).
    /// Khi API tự stream mà file không tồn tại thì trả <c>null</c>; khi dùng X-Accel-Redirect thì không kiểm tra, Nginx trả 404.
    /// </summary>
    PlaybackFileLocation? Locate(string encodedDirectoryName, string fileName);
}

/// <param name="PhysicalPath">Đường dẫn tuyệt đối của file trên đĩa của container <c>api</c>.</param>
/// <param name="AccelRedirectPath">Đường dẫn nội bộ cho header X-Accel-Redirect; <c>null</c> nghĩa là API tự stream file.</param>
public sealed record PlaybackFileLocation(string PhysicalPath, string? AccelRedirectPath);
