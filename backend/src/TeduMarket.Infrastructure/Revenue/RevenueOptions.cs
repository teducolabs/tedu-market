namespace TeduMarket.Infrastructure.Revenue;

/// <summary>Cấu hình mục <c>Revenue</c>, đặt trong <c>appsettings.json</c> theo FR-38.</summary>
public sealed class RevenueOptions
{
    public const string SectionName = "Revenue";

    /// <summary>Tỷ lệ chia chung (%) cho Instructor không có Tỷ lệ chia riêng, số nguyên 0-100.</summary>
    public int DefaultShareRate { get; set; } = 70;
}
