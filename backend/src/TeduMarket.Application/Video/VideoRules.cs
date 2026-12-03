using VideoAggregate = TeduMarket.Domain.Video.Video;

namespace TeduMarket.Application.Video;

/// <summary>Quy tắc file Video nhận vào: chỉ mp4, tối đa 1 GB (FR-35).</summary>
public static class VideoRules
{
    public const long MaxSizeBytes = VideoAggregate.MaxSizeBytes;

    /// <summary>Số byte đầu cần đọc để nhận ra mp4: 4 byte độ dài hộp + chữ <c>ftyp</c>.</summary>
    public const int HeaderLength = 8;

    public static bool HasMp4Extension(string? fileName) =>
        !string.IsNullOrWhiteSpace(fileName) && fileName.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase);

    /// <summary>File mp4 (ISO base media) mở đầu bằng hộp <c>ftyp</c> ở byte 4–7.</summary>
    public static bool HasMp4Signature(ReadOnlySpan<byte> header) =>
        header.Length >= HeaderLength && header.Slice(4, 4).SequenceEqual("ftyp"u8);

    /// <summary>Tên thư mục HLS của một file gốc: tên file gốc bỏ đuôi, nên mỗi lần tải lại có thư mục riêng (T39).</summary>
    public static string EncodedDirectoryName(string sourceFileName) => Path.GetFileNameWithoutExtension(sourceFileName);

    public static string NewSourceFileName() => $"{Guid.NewGuid():N}.mp4";
}
