namespace TeduMarket.Application.Video;

/// <summary>Quy tắc file được phục vụ qua Token phát: chỉ playlist, segment và khóa của thư mục HLS (T39), không file nào khác.</summary>
public static class PlaybackFileRules
{
    public const string PlaylistFileName = "playlist.m3u8";
    public const string KeyFileName = "key.bin";

    private const string _segmentPrefix = "segment";
    private const string _segmentExtension = ".ts";
    private const string _playlistContentType = "application/vnd.apple.mpegurl";
    private const string _segmentContentType = "video/mp2t";
    private const string _keyContentType = "application/octet-stream";

    /// <summary>Đường dẫn công khai tới playlist của Token phát; segment và khóa là đường dẫn tương đối cùng thư mục nên không cần viết lại playlist.</summary>
    public static string PlaylistUrl(string token) => $"/api/v1/video-playback/{token}/{PlaylistFileName}";

    /// <summary>Loại nội dung của file được phép; <c>null</c> nếu tên không thuộc danh sách (kể cả tên có dấu phân cách thư mục).</summary>
    public static string? FindContentType(string fileName)
    {
        if (fileName == PlaylistFileName)
        {
            return _playlistContentType;
        }

        if (fileName == KeyFileName)
        {
            return _keyContentType;
        }

        return IsSegment(fileName) ? _segmentContentType : null;
    }

    public static bool IsKey(string fileName) => fileName == KeyFileName;

    private static bool IsSegment(string fileName)
    {
        if (!fileName.StartsWith(_segmentPrefix, StringComparison.Ordinal) || !fileName.EndsWith(_segmentExtension, StringComparison.Ordinal))
        {
            return false;
        }

        var number = fileName.AsSpan(_segmentPrefix.Length, fileName.Length - _segmentPrefix.Length - _segmentExtension.Length);
        return number.Length > 0 && number.Length <= 10 && !number.ContainsAnyExceptInRange('0', '9');
    }
}
