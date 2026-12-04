namespace TeduMarket.Application.Revenue;

/// <summary>
/// Sao chép Tỷ lệ chia vào Đơn và ghi Khoản chia chờ duyệt cho từng khóa khi Đơn Đã thanh toán (FR-38). Chạy trong transaction
/// đang mở của bộ ghi chuyển Đơn sang Đã thanh toán; các Khoản chia mới được lưu cùng lần <c>SaveChanges</c> của bộ ghi đó.
/// </summary>
public interface IRevenueShareRecorder
{
    /// <summary>
    /// Mỗi khóa trong Đơn: tỷ lệ chưa có thì lấy Tỷ lệ chia riêng của Instructor, ngược lại Tỷ lệ chia chung, rồi giữ cố định;
    /// khóa chưa có Khoản chia thì thêm một Khoản chia chờ duyệt. Gọi lại cho cùng Đơn không đổi tỷ lệ cũ và không tạo Khoản chia trùng.
    /// </summary>
    Task RecordAsync(Guid orderId, DateTimeOffset now, CancellationToken cancellationToken);
}
