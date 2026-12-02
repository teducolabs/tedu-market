using Microsoft.EntityFrameworkCore;
using TeduMarket.Application.Payment;
using TeduMarket.Domain.Order;
using TeduMarket.Domain.Payment;
using TeduMarket.Infrastructure.Persistence;
using OrderAggregate = TeduMarket.Domain.Order.Order;
using PaymentAggregate = TeduMarket.Domain.Payment.Payment;

namespace TeduMarket.Infrastructure.Payment;

internal sealed class OrderOnHoldRecorder(AppDbContext dbContext) : IOrderOnHoldRecorder
{
    public async Task<bool> TryRecordOnHoldAsync(
        Guid orderId, PaymentAggregate payment, AmountDiscrepancy? discrepancy, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        // UPDATE có điều kiện: Đơn đã Paid (hook khác thắng trước) thì không đụng và không ghi gì (NFR-04).
        var updated = await dbContext.Set<OrderAggregate>()
            .Where(order => order.OrderId == orderId && order.Status != OrderStatus.Paid)
            .ExecuteUpdateAsync(setters => setters.SetProperty(order => order.Status, OrderStatus.OnHold), cancellationToken);
        if (updated == 0)
        {
            return false;
        }

        dbContext.Set<PaymentAggregate>().Add(payment);
        if (discrepancy is not null)
        {
            dbContext.Set<AmountDiscrepancy>().Add(discrepancy);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
