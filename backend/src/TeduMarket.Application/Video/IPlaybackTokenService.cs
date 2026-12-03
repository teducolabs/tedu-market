namespace TeduMarket.Application.Video;

/// <summary>Cấp và đọc Token phát: chuỗi có chữ ký, hết hạn sau một thời gian, gắn với đúng một thư mục HLS; kiểm tra không truy vấn DB (NFR-20, NFR-21).</summary>
public interface IPlaybackTokenService
{
    /// <summary>Cấp Token phát cho thư mục HLS <paramref name="encodedDirectoryName"/>.</summary>
    PlaybackToken Issue(string encodedDirectoryName);

    /// <summary>Tên thư mục HLS mà <paramref name="token"/> cho phép đọc; <c>null</c> nếu sai chữ ký, sai định dạng hoặc đã hết hạn.</summary>
    string? ReadEncodedDirectoryName(string token);
}

/// <param name="Value">Chuỗi Token phát, an toàn để đặt trong đường dẫn URL.</param>
/// <param name="ExpiresAt">Thời điểm Token phát hết hạn.</param>
public sealed record PlaybackToken(string Value, DateTimeOffset ExpiresAt);
