using Microsoft.Extensions.Time.Testing;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Order;
using TeduMarket.Application.Order.Queries.GetOrder;
using TeduMarket.Application.Payment;
using TeduMarket.Application.Payment.Queries.GetOrderPayment;
using TeduMarket.Application.Tests.Course;
using TeduMarket.Application.Tests.Instructor;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Tests.Payment;

internal sealed class FakePaymentAccountProvider(PaymentAccount? account = null) : IPaymentAccountProvider
{
    public PaymentAccount GetAccount() => account ?? new PaymentAccount("970422", "0123456789", "TEDU MARKET");
}

[Trait("Category", "Unit")]
public sealed class OrderPaymentQueryHandlerTests
{
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 2, 9, 0, 0, TimeSpan.Zero));
    private readonly Guid _studentId = Guid.NewGuid();
    private readonly FakeOrderReader _orders = new();

    private OrderDto AddOrder(string status = "New", TimeSpan? expiresIn = null, Guid? ownerId = null)
    {
        var order = new OrderDto(
            Guid.NewGuid(), "ABCDEFGH23", status, [], null, 300_000m, 10_000m, 290_000m,
            _clock.GetUtcNow(), _clock.GetUtcNow() + (expiresIn ?? TimeSpan.FromMinutes(15)));
        _orders.Owned.Add((ownerId ?? _studentId, order));
        return order;
    }

    private GetOrderPaymentQueryHandler PaymentHandler(string? role = RoleNames.Student) =>
        new(new FakeCurrentUser(role ?? string.Empty, _studentId), _orders, new FakePaymentAccountProvider(), _clock);

    private GetOrderQueryHandler OrderHandler(string? role = RoleNames.Student) =>
        new(new FakeCurrentUser(role ?? string.Empty, _studentId), _orders);

    [Fact]
    public async Task HandlePayment_NewOrder_ReturnsQrWithAmountAndTransferContentAsync()
    {
        // Arrange
        var order = AddOrder();

        // Act
        var payment = await PaymentHandler().Handle(new GetOrderPaymentQuery(order.OrderId), CancellationToken.None);

        // Assert
        Assert.Equal(290_000m, payment.Amount);
        Assert.Equal("ABCDEFGH23", payment.TransferContent);
        Assert.Contains("5406290000", payment.QrPayload, StringComparison.Ordinal);
        Assert.Contains("0810ABCDEFGH23", payment.QrPayload, StringComparison.Ordinal);
        Assert.Equal("0123456789", payment.AccountNumber);
    }

    [Theory]
    [InlineData("OnHold")]
    [InlineData("Paid")]
    [InlineData("Cancelled")]
    [InlineData("Expired")]
    public async Task HandlePayment_OrderNotNew_ThrowsOrderNotPayableAsync(string status)
    {
        // Arrange
        var order = AddOrder(status);

        // Act
        async Task Act() => await PaymentHandler().Handle(new GetOrderPaymentQuery(order.OrderId), CancellationToken.None);

        // Assert
        Assert.Equal("ORDER_NOT_PAYABLE", (await Assert.ThrowsAsync<DomainException>(Act)).ErrorCode);
    }

    [Fact]
    public async Task HandlePayment_NewOrderPastExpiry_ThrowsOrderNotPayableAsync()
    {
        // Arrange
        var order = AddOrder(expiresIn: TimeSpan.FromMinutes(-1));

        // Act
        async Task Act() => await PaymentHandler().Handle(new GetOrderPaymentQuery(order.OrderId), CancellationToken.None);

        // Assert
        Assert.Equal("ORDER_NOT_PAYABLE", (await Assert.ThrowsAsync<DomainException>(Act)).ErrorCode);
    }

    [Fact]
    public async Task HandlePayment_OrderOfAnotherStudent_ThrowsNotFoundAsync()
    {
        // Arrange
        var order = AddOrder(ownerId: Guid.NewGuid());

        // Act
        async Task Act() => await PaymentHandler().Handle(new GetOrderPaymentQuery(order.OrderId), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(Act);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(RoleNames.Admin)]
    public async Task HandlePayment_NotStudent_ThrowsForbiddenAsync(string? role)
    {
        // Arrange
        var order = AddOrder();

        // Act
        async Task Act() => await PaymentHandler(role).Handle(new GetOrderPaymentQuery(order.OrderId), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(Act);
    }

    [Fact]
    public async Task HandleOrder_OwnOrder_ReturnsStatusAsync()
    {
        // Arrange
        var order = AddOrder("Paid");

        // Act
        var result = await OrderHandler().Handle(new GetOrderQuery(order.OrderId), CancellationToken.None);

        // Assert
        Assert.Equal("Paid", result.Status);
    }

    [Fact]
    public async Task HandleOrder_OrderOfAnotherStudent_ThrowsNotFoundAsync()
    {
        // Arrange
        var order = AddOrder(ownerId: Guid.NewGuid());

        // Act
        async Task Act() => await OrderHandler().Handle(new GetOrderQuery(order.OrderId), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(Act);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(RoleNames.Instructor)]
    public async Task HandleOrder_NotStudent_ThrowsForbiddenAsync(string? role)
    {
        // Arrange
        var order = AddOrder();

        // Act
        async Task Act() => await OrderHandler(role).Handle(new GetOrderQuery(order.OrderId), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(Act);
    }
}
