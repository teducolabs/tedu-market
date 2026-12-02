namespace TeduMarket.Infrastructure.Order;

/// <summary>Cấu hình mục <c>OrderExpiration</c>.</summary>
public sealed class OrderExpirationOptions
{
    public const string SectionName = "OrderExpiration";

    /// <summary>Tắt để không chạy vòng quét (test cần gọi tay từng lượt).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Chu kỳ quét (30 giây theo FR-32, FR-52).</summary>
    public TimeSpan PollingInterval { get; set; } = TimeSpan.FromSeconds(30);
}
