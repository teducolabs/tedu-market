using Microsoft.EntityFrameworkCore;
using TeduMarket.Domain.Order;
using TeduMarket.Infrastructure.Persistence;
using OrderAggregate = TeduMarket.Domain.Order.Order;

namespace TeduMarket.Infrastructure.Order;

internal sealed class OrderRepository(AppDbContext dbContext) : IOrderRepository
{
    public void Add(OrderAggregate order) => dbContext.Set<OrderAggregate>().Add(order);

    public Task<OrderAggregate?> FindByIdempotencyKeyAsync(Guid studentId, string idempotencyKey, CancellationToken cancellationToken) =>
        dbContext.Set<OrderAggregate>().Include(order => order.Items)
            .SingleOrDefaultAsync(order => order.StudentId == studentId && order.IdempotencyKey == idempotencyKey, cancellationToken);

    public Task<OrderAggregate?> FindByIdAsync(Guid orderId, CancellationToken cancellationToken) =>
        dbContext.Set<OrderAggregate>().AsNoTracking().Include(order => order.Items)
            .SingleOrDefaultAsync(order => order.OrderId == orderId, cancellationToken);

    public Task<OrderAggregate?> FindByOrderCodeAsync(string orderCode, CancellationToken cancellationToken) =>
        dbContext.Set<OrderAggregate>().AsNoTracking().Include(order => order.Items)
            .SingleOrDefaultAsync(order => order.OrderCode == orderCode, cancellationToken);

    public async Task<IReadOnlyCollection<Guid>> FindCourseIdsInActiveOrdersAsync(
        Guid studentId, IReadOnlyCollection<Guid> courseIds, DateTimeOffset now, CancellationToken cancellationToken) =>
        await dbContext.Set<OrderAggregate>()
            .Where(order => order.StudentId == studentId
                && (order.Status == OrderStatus.OnHold || (order.Status == OrderStatus.New && order.ExpiresAt > now)))
            .SelectMany(order => order.Items)
            .Where(item => courseIds.Contains(item.CourseId))
            .Select(item => item.CourseId)
            .Distinct()
            .ToListAsync(cancellationToken);
}
