namespace TeduMarket.Application.Video;

/// <summary>Cổng tới thư mục Video ngoài wwwroot; Infrastructure cài đặt bằng file hệ thống (FR-35, NFR-21).</summary>
public interface IVideoStorage
{
    /// <summary>Mở luồng ghi file gốc <paramref name="sourceFileName"/> (tên do hệ thống sinh, không phải tên người dùng gửi).</summary>
    Stream OpenSourceWrite(string sourceFileName);

    /// <summary>Xóa file gốc không còn dùng; cố gắng hết sức, lỗi chỉ ghi log và không làm hỏng thao tác đã lưu.</summary>
    Task DeleteSourceAsync(string sourceFileName, CancellationToken cancellationToken);

    /// <summary>Xóa kết quả HLS đã mã hóa từ file gốc <paramref name="sourceFileName"/>; cố gắng hết sức như <see cref="DeleteSourceAsync"/>.</summary>
    Task DeleteEncodedAsync(string sourceFileName, CancellationToken cancellationToken);
}
