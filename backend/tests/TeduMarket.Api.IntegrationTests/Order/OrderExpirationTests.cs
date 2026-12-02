using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using TeduMarket.Api.IntegrationTests.Common;
using TeduMarket.Api.IntegrationTests.Identity;
using TeduMarket.Domain.Identity;
using TeduMarket.Infrastructure.Order;
using TeduMarket.Infrastructure.Persistence;

namespace TeduMarket.Api.IntegrationTests.Order;

/// <summary>Luồng: job quét Đơn Mới quá 15 phút → Hết hạn, Hết hạn quá 1 giờ → Đã hủy (T48, FR-32, FR-52).</summary>
[Trait("Category", "Integration")]
[Collection(PostgresTestGroup.Name)]
public sealed class OrderExpirationTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
{
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 2, 9, 0, 0, TimeSpan.Zero));
    private IdentityTestHost? _host;
    private Guid _studentId;

    private IdentityTestHost Host => _host!;

    public async Task InitializeAsync()
    {
        _host = new IdentityTestHost(await postgres.CreateDatabaseAsync(), clock: _clock);
        _studentId = await _host.CreateUserAsync(RoleNames.Student);
    }

    public async Task DisposeAsync()
    {
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }
    }

    public void Dispose() => _host?.Dispose();

    [Fact]
    public async Task Process_NewOrderPastFifteenMinutes_BecomesExpiredAsync()
    {
        // Arrange
        var orderId = await InsertOrderAsync("New", _clock.GetUtcNow().AddMinutes(15));
        _clock.Advance(TimeSpan.FromMinutes(15));

        // Act
        var result = await ProcessAsync();

        // Assert
        Assert.Equal(new OrderExpirationResult(1, 0), result);
        Assert.Equal("Expired", await StatusAsync(orderId));
    }

    [Fact]
    public async Task Process_NewOrderBeforeExpiry_StaysNewAsync()
    {
        // Arrange
        var orderId = await InsertOrderAsync("New", _clock.GetUtcNow().AddMinutes(15));
        _clock.Advance(TimeSpan.FromMinutes(14));

        // Act
        var result = await ProcessAsync();

        // Assert
        Assert.Equal(new OrderExpirationResult(0, 0), result);
        Assert.Equal("New", await StatusAsync(orderId));
    }

    [Fact]
    public async Task Process_ExpiredOrderPastOneHour_BecomesCancelledAsync()
    {
        // Arrange
        var orderId = await InsertOrderAsync("Expired", _clock.GetUtcNow().AddMinutes(15));
        _clock.Advance(TimeSpan.FromMinutes(15) + TimeSpan.FromHours(1));

        // Act
        var result = await ProcessAsync();

        // Assert
        Assert.Equal(new OrderExpirationResult(0, 1), result);
        Assert.Equal("Cancelled", await StatusAsync(orderId));
    }

    [Fact]
    public async Task Process_ExpiredOrderBeforeOneHour_StaysExpiredAsync()
    {
        // Arrange
        var orderId = await InsertOrderAsync("Expired", _clock.GetUtcNow().AddMinutes(15));
        _clock.Advance(TimeSpan.FromMinutes(15) + TimeSpan.FromMinutes(59));

        // Act
        var result = await ProcessAsync();

        // Assert
        Assert.Equal(new OrderExpirationResult(0, 0), result);
        Assert.Equal("Expired", await StatusAsync(orderId));
    }

    [Fact]
    public async Task Process_NewOrderJustExpired_IsNotCancelledInSamePassAsync()
    {
        // Arrange
        var orderId = await InsertOrderAsync("New", _clock.GetUtcNow().AddMinutes(15));
        _clock.Advance(TimeSpan.FromMinutes(16));

        // Act
        await ProcessAsync();
        var second = await ProcessAsync();

        // Assert
        Assert.Equal(new OrderExpirationResult(0, 0), second);
        Assert.Equal("Expired", await StatusAsync(orderId));
    }

    [Theory]
    [InlineData("Paid")]
    [InlineData("OnHold")]
    [InlineData("Cancelled")]
    public async Task Process_OrderInOtherStatusLongPastExpiry_IsUntouchedAsync(string status)
    {
        // Arrange
        var orderId = await InsertOrderAsync(status, _clock.GetUtcNow().AddMinutes(15));
        _clock.Advance(TimeSpan.FromDays(2));

        // Act
        var result = await ProcessAsync();

        // Assert
        Assert.Equal(new OrderExpirationResult(0, 0), result);
        Assert.Equal(status, await StatusAsync(orderId));
    }

    [Fact]
    public async Task Process_PaidMeanwhile_IsNotOverwrittenByConcurrentScansAsync()
    {
        // Arrange
        var expiring = await InsertOrderAsync("New", _clock.GetUtcNow().AddMinutes(15));
        var paid = await InsertOrderAsync("Paid", _clock.GetUtcNow().AddMinutes(15));
        _clock.Advance(TimeSpan.FromMinutes(20));

        // Act
        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => ProcessAsync()));

        // Assert
        Assert.Equal(1, results.Sum(result => result.Expired));
        Assert.Equal("Expired", await StatusAsync(expiring));
        Assert.Equal("Paid", await StatusAsync(paid));
    }

    private Task<OrderExpirationResult> ProcessAsync() =>
        Host.Services.GetRequiredService<OrderExpirationProcessor>().ProcessAsync(CancellationToken.None);

    private async Task<Guid> InsertOrderAsync(string status, DateTimeOffset expiresAt)
    {
        var orderId = Guid.NewGuid();
        var code = Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();
        await using var scope = Host.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO orders (order_id, order_code, student_id, status, list_total, discount_amount, final_price, idempotency_key, created_at, expires_at)
            VALUES ({orderId}, {code}, {_studentId}, {status}, 100000, 0, 100000, {Guid.NewGuid().ToString("N")}, {expiresAt.AddMinutes(-15)}, {expiresAt})
            """);
        return orderId;
    }

    private async Task<string> StatusAsync(Guid orderId)
    {
        await using var scope = Host.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return (await dbContext.Database.SqlQuery<string>($"SELECT status AS \"Value\" FROM orders WHERE order_id = {orderId}").ToListAsync()).Single();
    }
}
