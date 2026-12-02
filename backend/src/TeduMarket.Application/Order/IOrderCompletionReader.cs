namespace TeduMarket.Application.Order;

/// <summary>Dữ liệu để gửi email hoàn thành Đơn (FR-14): Mã đơn, email Học viên, tên các Khóa học và Giá cuối.</summary>
public sealed record OrderCompletionDto(string OrderCode, string StudentEmail, IReadOnlyList<string> CourseTitles, decimal FinalPrice);

/// <summary>Cổng đọc Đơn phía Application (Dapper) cho email hoàn thành Đơn; không kiểm tra sở hữu vì chỉ job nền gọi.</summary>
public interface IOrderCompletionReader
{
    /// <summary>Đơn đã <c>Paid</c> kèm dữ liệu email; <c>null</c> khi Đơn không tồn tại hoặc Học viên không có email.</summary>
    Task<OrderCompletionDto?> FindAsync(Guid orderId, CancellationToken cancellationToken);
}
