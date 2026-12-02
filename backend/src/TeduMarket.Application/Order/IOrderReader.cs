namespace TeduMarket.Application.Order;

/// <summary>Cổng đọc Đơn phía Application (Dapper); Course hỏi khóa đã có Đơn chưa qua đây (6.3).</summary>
public interface IOrderReader
{
    /// <summary>Khóa học đã nằm trong Đơn nào (bất kỳ trạng thái) chưa.</summary>
    Task<bool> HasAnyForCourseAsync(Guid courseId, CancellationToken cancellationToken);

    /// <summary>Đơn của chính Học viên kèm các khóa; <c>null</c> khi không có hoặc thuộc người khác (không lộ Đơn của người khác).</summary>
    Task<OrderDto?> FindOwnedAsync(Guid orderId, Guid studentId, CancellationToken cancellationToken);
}
