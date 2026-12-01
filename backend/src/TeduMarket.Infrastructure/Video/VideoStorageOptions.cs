namespace TeduMarket.Infrastructure.Video;

/// <summary>Cấu hình mục <c>VideoStorage</c>: thư mục Video nằm ngoài wwwroot, chỉ phục vụ qua endpoint kiểm tra quyền (NFR-21).</summary>
public sealed class VideoStorageOptions
{
    public const string SectionName = "VideoStorage";

    /// <summary>Thư mục gốc của Video; tương đối thì tính từ thư mục chạy API. Production là volume riêng (docs/deploy.md).</summary>
    public string RootPath { get; set; } = "video-data";

    /// <summary>Thư mục con chứa file mp4 gốc vừa nhận, chờ worker ffmpeg (T39).</summary>
    public string SourceDirectory { get; set; } = "sources";
}
