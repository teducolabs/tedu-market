namespace TeduMarket.Infrastructure.Video;

/// <summary>Cấu hình mục <c>VideoPlayback</c>: khóa ký Token phát (bí mật, không commit; NFR-21) và cách phục vụ file HLS.</summary>
public sealed class VideoPlaybackOptions
{
    public const string SectionName = "VideoPlayback";

    /// <summary>Khóa ký HMAC của Token phát; trống thì không cấp và không đọc được Token phát. Sinh bằng <c>openssl rand -hex 32</c>.</summary>
    public string SigningKey { get; set; } = string.Empty;

    /// <summary>Thời hạn Token phát; phải đủ dài để xem hết một Bài học vì mọi segment dùng chung token.</summary>
    public TimeSpan TokenLifetime { get; set; } = TimeSpan.FromHours(4);

    /// <summary>
    /// Tiền tố vị trí nội bộ của Nginx (<c>internal</c>, alias vào thư mục HLS) để API trả X-Accel-Redirect, ví dụ <c>/protected-video/</c>.
    /// Trống (dev, test) thì API tự stream file.
    /// </summary>
    public string AccelRedirectPrefix { get; set; } = string.Empty;
}
