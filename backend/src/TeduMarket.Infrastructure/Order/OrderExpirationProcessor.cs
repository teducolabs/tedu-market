using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TeduMarket.Domain.Order;
using TeduMarket.Infrastructure.Persistence;
using OrderAggregate = TeduMarket.Domain.Order.Order;

namespace TeduMarket.Infrastructure.Order;

/// <summary>Số Đơn đã đổi trạng thái trong một lượt quét.</summary>
public sealed record OrderExpirationResult(int Expired, int Cancelled);

/// <summary>
/// Một lượt quét Đơn quá hạn: Mới quá <c>ExpiresAt</c> → Hết hạn (FR-32); Hết hạn quá <see cref="OrderAggregate.ExpiredGracePeriod"/>
/// kể từ <c>ExpiresAt</c> → Đã hủy (FR-52). Mỗi bước là một UPDATE có điều kiện trạng thái theo index <c>(status, expires_at)</c>,
/// nên Hook thanh toán hay Admin đổi Đơn đồng thời không bị ghi đè và nhiều instance quét song song vẫn đúng.
/// </summary>
public sealed class OrderExpirationProcessor(IServiceScopeFactory scopeFactory, TimeProvider clock)
{
    public async Task<OrderExpirationResult> ProcessAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var orders = scope.ServiceProvider.GetRequiredService<AppDbContext>().Set<OrderAggregate>();
        var now = clock.GetUtcNow();
        var cancelBefore = now - OrderAggregate.ExpiredGracePeriod;

        // Hủy trước: Đơn vừa Hết hạn ở bước dưới phải đợi đủ 1 giờ, không bị hủy ngay trong cùng lượt khi nó chỉ mới quá hạn.
        var cancelled = await orders
            .Where(order => order.Status == OrderStatus.Expired && order.ExpiresAt <= cancelBefore)
            .ExecuteUpdateAsync(setters => setters.SetProperty(order => order.Status, OrderStatus.Cancelled), cancellationToken);
        var expired = await orders
            .Where(order => order.Status == OrderStatus.New && order.ExpiresAt <= now)
            .ExecuteUpdateAsync(setters => setters.SetProperty(order => order.Status, OrderStatus.Expired), cancellationToken);
        return new OrderExpirationResult(expired, cancelled);
    }
}
