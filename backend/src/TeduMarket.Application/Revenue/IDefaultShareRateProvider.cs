namespace TeduMarket.Application.Revenue;

/// <summary>Cổng đọc Tỷ lệ chia chung (%) từ cấu hình hệ thống (FR-38); Infrastructure cài đặt từ <c>appsettings</c>.</summary>
public interface IDefaultShareRateProvider
{
    int DefaultShareRate { get; }
}
