using System.Buffers.Text;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using TeduMarket.Application.Video;

namespace TeduMarket.Infrastructure.Video;

/// <summary>
/// Token phát dạng <c>base64url(thư-mục-HLS.hạn-unix).base64url(HMAC-SHA256)</c>; kiểm tra chỉ tính lại chữ ký và so hạn,
/// không truy vấn DB nên mỗi segment phục vụ nhanh (NFR-20). Token chia sẻ được đến khi hết hạn (đánh đổi đã ghi decision log).
/// </summary>
public sealed class HmacPlaybackTokenService(IOptions<VideoPlaybackOptions> options, TimeProvider clock) : IPlaybackTokenService
{
    private const char _payloadSeparator = '.';
    private const char _signatureSeparator = '.';

    public PlaybackToken Issue(string encodedDirectoryName)
    {
        var expiresAt = clock.GetUtcNow().Add(options.Value.TokenLifetime);
        var payload = $"{encodedDirectoryName}{_payloadSeparator}{expiresAt.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)}";
        var payloadBytes = Encoding.UTF8.GetBytes(payload);
        var value = $"{Base64Url.EncodeToString(payloadBytes)}{_signatureSeparator}{Base64Url.EncodeToString(Sign(payloadBytes))}";
        return new PlaybackToken(value, expiresAt);
    }

    public string? ReadEncodedDirectoryName(string token)
    {
        if (string.IsNullOrEmpty(options.Value.SigningKey))
        {
            return null;
        }

        var parts = token.Split(_signatureSeparator);
        if (parts.Length != 2 || !Base64Url.IsValid(parts[0]) || !Base64Url.IsValid(parts[1]))
        {
            return null;
        }

        var payloadBytes = Base64Url.DecodeFromChars(parts[0]);
        var signature = Base64Url.DecodeFromChars(parts[1]);
        if (!CryptographicOperations.FixedTimeEquals(Sign(payloadBytes), signature))
        {
            return null;
        }

        var payload = Encoding.UTF8.GetString(payloadBytes);
        var separatorIndex = payload.LastIndexOf(_payloadSeparator);
        if (separatorIndex <= 0
            || !long.TryParse(payload.AsSpan(separatorIndex + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var expiresAtSeconds)
            || clock.GetUtcNow().ToUnixTimeSeconds() >= expiresAtSeconds)
        {
            return null;
        }

        return payload[..separatorIndex];
    }

    private byte[] Sign(byte[] payload)
    {
        var key = options.Value.SigningKey;
        if (string.IsNullOrEmpty(key))
        {
            throw new InvalidOperationException("Chưa cấu hình VideoPlayback:SigningKey");
        }

        return HMACSHA256.HashData(Encoding.UTF8.GetBytes(key), payload);
    }
}
