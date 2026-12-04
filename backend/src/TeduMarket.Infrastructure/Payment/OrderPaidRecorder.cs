using Microsoft.EntityFrameworkCore;
using TeduMarket.Application.Payment;
using TeduMarket.Application.Revenue;
using TeduMarket.Domain.Order;
using TeduMarket.Domain.Outbox;
using TeduMarket.Infrastructure.Persistence;
using OrderAggregate = TeduMarket.Domain.Order.Order;
using PaymentAggregate = TeduMarket.Domain.Payment.Payment;

namespace TeduMarket.Infrastructure.Payment;

internal sealed class OrderPaidRecorder(AppDbContext dbContext, IRevenueShareRecorder revenueShareRecorder) : IOrderPaidRecorder
{
    public async Task<bool> TryRecordPaidAsync(
        Guid orderId, PaymentAggregate payment, OutboxMessage message, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        // Một câu UPDATE có điều kiện trạng thái: Hook gọi đồng thời chỉ một lần thấy 1 dòng bị đổi (NFR-04).
        var updated = await dbContext.Set<OrderAggregate>()
            .Where(order => order.OrderId == orderId
                && (order.Status == OrderStatus.OnHold || (order.Status == OrderStatus.New && order.ExpiresAt > now)))
            .ExecuteUpdateAsync(setters => setters.SetProperty(order => order.Status, OrderStatus.Paid), cancellationToken);
        if (updated == 0)
        {
            return false;
        }

        await revenueShareRecorder.RecordAsync(orderId, now, cancellationToken);
        dbContext.Set<PaymentAggregate>().Add(payment);
        dbContext.Set<OutboxMessage>().Add(message);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
