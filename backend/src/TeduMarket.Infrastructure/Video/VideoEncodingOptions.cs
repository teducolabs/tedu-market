namespace TeduMarket.Infrastructure.Video;

/// <summary>Cấu hình mục <c>VideoEncoding</c>: worker ffmpeg tạo HLS AES-128 chạy nền (FR-35, NFR-12).</summary>
public sealed class VideoEncodingOptions
{
    public const string SectionName = "VideoEncoding";

    /// <summary>Tắt để không chạy vòng thăm dò (test tự gọi từng lượt).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Chu kỳ thăm dò Video đang xử lý.</summary>
    public TimeSpan PollingInterval { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>Số tiến trình ffmpeg chạy song song tối đa, để không chiếm hết CPU của API (NFR-12).</summary>
    public int MaxParallelEncodings { get; set; } = 2;

    /// <summary>Độ dài mỗi segment HLS (giây); 2–4 giây để bắt đầu phát nhanh (NFR-20).</summary>
    public int SegmentSeconds { get; set; } = 4;

    /// <summary>Thời gian tối đa cho một lần chạy ffmpeg; quá hạn thì dừng tiến trình và đặt Video về Lỗi.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>Đường dẫn tới ffmpeg; mặc định tìm trong PATH (image <c>api</c> cài sẵn).</summary>
    public string FfmpegPath { get; set; } = "ffmpeg";
}
