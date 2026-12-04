using Microsoft.EntityFrameworkCore;
using TeduMarket.Application.Order;
using TeduMarket.Application.Revenue;
using TeduMarket.Domain.Order;
using TeduMarket.Domain.Outbox;
using TeduMarket.Infrastructure.Persistence;
using EnrollmentAggregate = TeduMarket.Domain.Enrollment.Enrollment;
using OrderAggregate = TeduMarket.Domain.Order.Order;

namespace TeduMarket.Infrastructure.Order;

internal sealed class OrderResolutionRecorder(AppDbContext dbContext, IRevenueShareRecorder revenueShareRecorder) : IOrderResolutionRecorder
{
    public async Task<bool> TryRecordAsync(
        OrderAggregate order, OrderResolution resolution, OutboxMessage? paidMessage, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        // UPDATE có điều kiện theo trạng thái Admin vừa thấy: hook hoặc Admin khác đổi Đơn trước thì không đổi dòng nào (NFR-04).
        var updated = await dbContext.Set<OrderAggregate>()
            .Where(candidate => candidate.OrderId == order.OrderId && candidate.Status == resolution.PreviousStatus)
            .ExecuteUpdateAsync(setters => setters.SetProperty(candidate => candidate.Status, resolution.Status), cancellationToken);
        if (updated == 0)
        {
            return false;
        }

        if (resolution.Status == OrderStatus.Cancelled && resolution.PreviousStatus == OrderStatus.Paid)
        {
            await RevokeEnrollmentsAsync(order, cancellationToken);
        }

        if (resolution.Status == OrderStatus.Paid)
        {
            await revenueShareRecorder.RecordAsync(order.OrderId, resolution.ResolvedAt, cancellationToken);
        }

        dbContext.Set<OrderResolution>().Add(resolution);
        if (paidMessage is not null)
        {
            dbContext.Set<OutboxMessage>().Add(paidMessage);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    // Khóa còn nằm trong Đơn Đã thanh toán khác của cùng Học viên thì giữ quyền học (Đơn Hết hạn được Admin chuyển Đã thanh toán có thể trùng khóa).
    private async Task RevokeEnrollmentsAsync(OrderAggregate order, CancellationToken cancellationToken)
    {
        var courseIds = order.Items.Select(item => item.CourseId).ToList();
        var keptCourseIds = dbContext.Set<OrderAggregate>()
            .Where(other => other.StudentId == order.StudentId && other.OrderId != order.OrderId && other.Status == OrderStatus.Paid)
            .SelectMany(other => other.Items)
            .Select(item => item.CourseId);
        await dbContext.Set<EnrollmentAggregate>()
            .Where(enrollment => enrollment.StudentId == order.StudentId
                && courseIds.Contains(enrollment.CourseId)
                && !keptCourseIds.Contains(enrollment.CourseId))
            .ExecuteDeleteAsync(cancellationToken);
    }
}
