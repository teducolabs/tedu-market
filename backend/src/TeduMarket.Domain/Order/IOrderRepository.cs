namespace TeduMarket.Domain.Order;

public interface IOrderRepository
{
    void Add(Order order);

    /// <summary>Tìm Đơn của Học viên theo khóa idempotency kèm các khóa trong Đơn; <c>null</c> khi chưa có.</summary>
    Task<Order?> FindByIdempotencyKeyAsync(Guid studentId, string idempotencyKey, CancellationToken cancellationToken);

    /// <summary>Tìm Đơn theo Id kèm các khóa, không theo dõi thay đổi; <c>null</c> khi không có.</summary>
    Task<Order?> FindByIdAsync(Guid orderId, CancellationToken cancellationToken);

    /// <summary>Tìm Đơn theo Mã đơn (đã viết hoa) kèm các khóa, không theo dõi thay đổi; <c>null</c> khi không có.</summary>
    Task<Order?> FindByOrderCodeAsync(string orderCode, CancellationToken cancellationToken);

    /// <summary>Trong <paramref name="courseIds"/>, các khóa đang nằm trong Đơn còn hiệu lực của Học viên (Mới còn hạn hoặc Đang chờ).</summary>
    Task<IReadOnlyCollection<Guid>> FindCourseIdsInActiveOrdersAsync(
        Guid studentId, IReadOnlyCollection<Guid> courseIds, DateTimeOffset now, CancellationToken cancellationToken);
}
