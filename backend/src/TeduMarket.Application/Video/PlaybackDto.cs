namespace TeduMarket.Application.Video;

/// <param name="PlaylistUrl">Đường dẫn playlist HLS kèm Token phát; player tải trực tiếp, không cần header Authorization.</param>
/// <param name="ExpiresAt">Thời điểm Token phát hết hạn; sau đó phải xin Token phát mới.</param>
public sealed record PlaybackDto(string PlaylistUrl, DateTimeOffset ExpiresAt);
