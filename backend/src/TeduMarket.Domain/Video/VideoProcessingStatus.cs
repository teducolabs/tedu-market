namespace TeduMarket.Domain.Video;

/// <summary>Trạng thái xử lý Video của Bài học sau upload (FR-35): đang xử lý, sẵn sàng hoặc lỗi.</summary>
public enum VideoProcessingStatus
{
    /// <summary>Đã nhận file, ffmpeg chạy nền (T39).</summary>
    Processing = 0,

    /// <summary>Đã xử lý xong, phát được.</summary>
    Ready = 1,

    /// <summary>ffmpeg lỗi; Học viên được gửi Báo lỗi video.</summary>
    Failed = 2,
}
