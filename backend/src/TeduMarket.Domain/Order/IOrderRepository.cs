namespace TeduMarket.Domain.Order;

public interface IOrderRepository
{
    void Add(Order order);

    /// <summary>Tìm Đơn của Học viên theo khóa idempotency kèm các khóa trong Đơn; <c>null</c> khi chưa có.</summary>
    Task<Order?> FindByIdempotencyKeyAsync(Guid studentId, string idempotencyKey, CancellationToken cancellationToken);

    /// <summary>Trong <paramref name="courseIds"/>, các khóa đang nằm trong Đơn còn hiệu lực của Học viên (Mới còn hạn hoặc Đang chờ).</summary>
    Task<IReadOnlyCollection<Guid>> FindCourseIdsInActiveOrdersAsync(
        Guid studentId, IReadOnlyCollection<Guid> courseIds, DateTimeOffset now, CancellationToken cancellationToken);
}
