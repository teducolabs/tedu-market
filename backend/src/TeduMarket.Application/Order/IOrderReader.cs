using TeduMarket.Application.Common.Paging;
using TeduMarket.Application.Order.Queries.ListManagedOrders;
using TeduMarket.Application.Order.Queries.ListOrderHistory;

namespace TeduMarket.Application.Order;

/// <summary>Cổng đọc Đơn phía Application (Dapper); Course hỏi khóa đã có Đơn chưa qua đây (6.3).</summary>
public interface IOrderReader
{
    /// <summary>Khóa học đã nằm trong Đơn nào (bất kỳ trạng thái) chưa.</summary>
    Task<bool> HasAnyForCourseAsync(Guid courseId, CancellationToken cancellationToken);

    /// <summary>Đơn của chính Học viên kèm các khóa; <c>null</c> khi không có hoặc thuộc người khác (không lộ Đơn của người khác).</summary>
    Task<OrderDto?> FindOwnedAsync(Guid orderId, Guid studentId, CancellationToken cancellationToken);

    /// <summary>Lịch sử đơn của chính Học viên, mới nhất trước; không bao giờ trả Đơn của người khác.</summary>
    Task<PagedResult<OrderHistoryDto>> ListOwnedAsync(Guid studentId, int pageNumber, int pageSize, CancellationToken cancellationToken);

    /// <summary>Mọi Đơn cho Admin, lọc theo trạng thái (<c>null</c> = tất cả); Đang chờ và Hết hạn xếp trước, rồi mới nhất trước.</summary>
    Task<PagedResult<ManagedOrderDto>> ListManagedAsync(string? status, int pageNumber, int pageSize, CancellationToken cancellationToken);
}
