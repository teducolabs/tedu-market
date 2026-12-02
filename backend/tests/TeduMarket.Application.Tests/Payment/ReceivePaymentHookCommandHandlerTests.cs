using System.Text.Json;
using Microsoft.Extensions.Time.Testing;
using TeduMarket.Application.Order;
using TeduMarket.Application.Payment;
using TeduMarket.Application.Payment.Commands.ReceivePaymentHook;
using TeduMarket.Application.Tests.Order;
using TeduMarket.Domain.Order;
using TeduMarket.Domain.Outbox;
using TeduMarket.Domain.Payment;
using OrderAggregate = TeduMarket.Domain.Order.Order;
using PaymentAggregate = TeduMarket.Domain.Payment.Payment;

namespace TeduMarket.Application.Tests.Payment;

internal sealed class FakePaymentHookAuthenticator(string token = "good-token") : IPaymentHookAuthenticator
{
    public bool IsValid(string? candidate) => candidate == token;
}

internal sealed class FakeOrderPaidRecorder(bool wins = true) : IOrderPaidRecorder
{
    public List<(Guid OrderId, PaymentAggregate Payment, OutboxMessage Message)> Recorded { get; } = [];

    public Task<bool> TryRecordPaidAsync(Guid orderId, PaymentAggregate payment, OutboxMessage message, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (wins)
        {
            Recorded.Add((orderId, payment, message));
        }

        return Task.FromResult(wins);
    }
}

internal sealed class FakeOrderOnHoldRecorder(bool wins = true) : IOrderOnHoldRecorder
{
    public List<(Guid OrderId, PaymentAggregate Payment, AmountDiscrepancy? Discrepancy)> Recorded { get; } = [];

    public Task<bool> TryRecordOnHoldAsync(Guid orderId, PaymentAggregate payment, AmountDiscrepancy? discrepancy, CancellationToken cancellationToken)
    {
        if (wins)
        {
            Recorded.Add((orderId, payment, discrepancy));
        }

        return Task.FromResult(wins);
    }
}

[Trait("Category", "Unit")]
public sealed class ReceivePaymentHookCommandHandlerTests
{
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 2, 9, 0, 0, TimeSpan.Zero));
    private readonly Guid _studentId = Guid.NewGuid();
    private readonly Guid _courseId = Guid.NewGuid();
    private readonly FakeOrderPaidRecorder _recorder = new();
    private readonly FakeOrderOnHoldRecorder _onHoldRecorder = new();

    private OrderAggregate NewOrder(OrderStatus status = OrderStatus.New)
    {
        var order = OrderAggregate.Create(_studentId, "key-1", null, [new OrderLine(_courseId, 100_000m, 90_000m)], _clock.GetUtcNow());
        typeof(OrderAggregate).GetProperty(nameof(OrderAggregate.Status))!.SetValue(order, status);
        return order;
    }

    private ReceivePaymentHookCommandHandler Handler(OrderAggregate? order, FakeOrderPaidRecorder? recorder = null, FakeOrderOnHoldRecorder? onHoldRecorder = null) =>
        new(
            new FakePaymentHookAuthenticator(),
            order is null ? new FakeOrderRepository() : new FakeOrderRepository(order),
            recorder ?? _recorder,
            onHoldRecorder ?? _onHoldRecorder,
            _clock);

    private static ReceivePaymentHookCommand Command(string? transferContent, decimal? amount = 90_000m, string? token = "good-token", string? reference = null) =>
        new(token, transferContent, amount, reference);

    [Fact]
    public async Task Handle_NewOrderExactAmount_RecordsPaidPaymentAndOutboxAsync()
    {
        // Arrange
        var order = NewOrder();

        // Act
        var result = await Handler(order).Handle(Command(order.OrderCode, reference: "FT1"), CancellationToken.None);

        // Assert
        Assert.Null(result.ErrorCode);
        Assert.Equal("Paid", result.OrderStatus);
        var recorded = Assert.Single(_recorder.Recorded);
        Assert.Equal(order.OrderId, recorded.OrderId);
        Assert.Equal(90_000m, recorded.Payment.Amount);
        Assert.Equal("FT1", recorded.Payment.TransactionReference);
        Assert.Equal(OrderPaidPayload.MessageType, recorded.Message.Type);
        var payload = JsonSerializer.Deserialize<OrderPaidPayload>(recorded.Message.Payload)!;
        Assert.Equal(order.OrderId, payload.OrderId);
        Assert.Equal(_studentId, payload.StudentId);
        Assert.Equal([_courseId], payload.CourseIds);
    }

    [Fact]
    public async Task Handle_LowercaseTransferContent_MatchesOrderAsync()
    {
        // Arrange
        var order = NewOrder();

        // Act
        var result = await Handler(order).Handle(Command($" {order.OrderCode.ToLowerInvariant()} "), CancellationToken.None);

        // Assert
        Assert.Equal("Paid", result.OrderStatus);
        Assert.Single(_recorder.Recorded);
    }

    [Fact]
    public async Task Handle_OnHoldOrderExactAmount_RecordsPaidAsync()
    {
        // Arrange
        var order = NewOrder(OrderStatus.OnHold);

        // Act
        var result = await Handler(order).Handle(Command(order.OrderCode), CancellationToken.None);

        // Assert
        Assert.Equal("Paid", result.OrderStatus);
        Assert.Single(_recorder.Recorded);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("wrong")]
    public async Task Handle_MissingOrWrongToken_ReturnsInvalidTokenWithoutRecordingAsync(string? token)
    {
        // Arrange
        var order = NewOrder();

        // Act
        var result = await Handler(order).Handle(Command(order.OrderCode, token: token), CancellationToken.None);

        // Assert
        Assert.Equal("INVALID_TOKEN", result.ErrorCode);
        Assert.Empty(_recorder.Recorded);
    }

    [Theory]
    [InlineData(null, 90_000d)]
    [InlineData("  ", 90_000d)]
    [InlineData("ABCDEFGH23", null)]
    [InlineData("ABCDEFGH23", 0d)]
    [InlineData("ABCDEFGH23", -1d)]
    [InlineData("ABCDEFGH23", 90_000.5)]
    public async Task Handle_InvalidBody_ReturnsInvalidRequestAsync(string? transferContent, double? amount)
    {
        // Arrange
        var order = NewOrder();

        // Act
        var result = await Handler(order).Handle(Command(transferContent, (decimal?)amount), CancellationToken.None);

        // Assert
        Assert.Equal("INVALID_REQUEST", result.ErrorCode);
        Assert.Empty(_recorder.Recorded);
    }

    [Fact]
    public async Task Handle_TooLongTransactionReference_ReturnsInvalidRequestAsync()
    {
        // Arrange
        var order = NewOrder();
        var reference = new string('x', PaymentAggregate.TransactionReferenceMaxLength + 1);

        // Act
        var result = await Handler(order).Handle(Command(order.OrderCode, reference: reference), CancellationToken.None);

        // Assert
        Assert.Equal("INVALID_REQUEST", result.ErrorCode);
        Assert.Empty(_recorder.Recorded);
    }

    [Fact]
    public async Task Handle_UnknownTransferContent_ReturnsOrderNotFoundAsync()
    {
        // Arrange
        var handler = Handler(order: null);

        // Act
        var result = await handler.Handle(Command("ZZZZZZZZZZ"), CancellationToken.None);

        // Assert
        Assert.Equal("ORDER_NOT_FOUND", result.ErrorCode);
        Assert.Empty(_recorder.Recorded);
    }

    [Fact]
    public async Task Handle_OrderAlreadyPaid_ReturnsOkWithoutChangeAsync()
    {
        // Arrange
        var order = NewOrder(OrderStatus.Paid);

        // Act
        var result = await Handler(order).Handle(Command(order.OrderCode), CancellationToken.None);

        // Assert
        Assert.Null(result.ErrorCode);
        Assert.Equal("Paid", result.OrderStatus);
        Assert.Empty(_recorder.Recorded);
    }

    [Theory]
    [InlineData(89_999, -1)]
    [InlineData(90_001, 1)]
    public async Task Handle_WrongAmountOnActiveOrder_RecordsDiscrepancyAndReturnsAmountMismatchAsync(int amount, int difference)
    {
        // Arrange
        var order = NewOrder();

        // Act
        var result = await Handler(order).Handle(Command(order.OrderCode, amount, reference: "FT2"), CancellationToken.None);

        // Assert
        Assert.Equal("AMOUNT_MISMATCH", result.ErrorCode);
        Assert.Empty(_recorder.Recorded);
        var recorded = Assert.Single(_onHoldRecorder.Recorded);
        Assert.Equal(order.OrderId, recorded.OrderId);
        Assert.Equal(amount, recorded.Payment.Amount);
        Assert.Equal("FT2", recorded.Payment.TransactionReference);
        Assert.NotNull(recorded.Discrepancy);
        Assert.Equal(recorded.Payment.PaymentId, recorded.Discrepancy.PaymentId);
        Assert.Equal(90_000m, recorded.Discrepancy.ExpectedAmount);
        Assert.Equal(difference, recorded.Discrepancy.Amount);
    }

    [Fact]
    public async Task Handle_WrongAmountOnOnHoldOrder_RecordsDiscrepancyAndReturnsAmountMismatchAsync()
    {
        // Arrange
        var order = NewOrder(OrderStatus.OnHold);

        // Act
        var result = await Handler(order).Handle(Command(order.OrderCode, 50_000), CancellationToken.None);

        // Assert
        Assert.Equal("AMOUNT_MISMATCH", result.ErrorCode);
        Assert.NotNull(Assert.Single(_onHoldRecorder.Recorded).Discrepancy);
    }

    [Theory]
    [InlineData(OrderStatus.Expired)]
    [InlineData(OrderStatus.Cancelled)]
    public async Task Handle_ExactAmountOnClosedOrder_RecordsPaymentWithoutDiscrepancyAndReturnsOnHoldAsync(OrderStatus status)
    {
        // Arrange
        var order = NewOrder(status);

        // Act
        var result = await Handler(order).Handle(Command(order.OrderCode), CancellationToken.None);

        // Assert
        Assert.Null(result.ErrorCode);
        Assert.Equal("OnHold", result.OrderStatus);
        Assert.Empty(_recorder.Recorded);
        var recorded = Assert.Single(_onHoldRecorder.Recorded);
        Assert.Equal(90_000m, recorded.Payment.Amount);
        Assert.Null(recorded.Discrepancy);
    }

    [Fact]
    public async Task Handle_NewOrderPastExpiry_RecordsPaymentAndReturnsOnHoldAsync()
    {
        // Arrange
        var order = NewOrder();
        _clock.Advance(OrderAggregate.PaymentWindow + TimeSpan.FromSeconds(1));

        // Act
        var result = await Handler(order).Handle(Command(order.OrderCode), CancellationToken.None);

        // Assert
        Assert.Null(result.ErrorCode);
        Assert.Equal("OnHold", result.OrderStatus);
        Assert.Empty(_recorder.Recorded);
        Assert.Single(_onHoldRecorder.Recorded);
    }

    [Fact]
    public async Task Handle_WrongAmountOnExpiredOrder_ReturnsAmountMismatchAndRecordsDiscrepancyAsync()
    {
        // Arrange
        var order = NewOrder(OrderStatus.Expired);

        // Act
        var result = await Handler(order).Handle(Command(order.OrderCode, 10_000), CancellationToken.None);

        // Assert
        Assert.Equal("AMOUNT_MISMATCH", result.ErrorCode);
        Assert.Equal(-80_000m, Assert.Single(_onHoldRecorder.Recorded).Discrepancy!.Amount);
    }

    [Fact]
    public async Task Handle_OnHoldRecorderLosesRaceToPaid_ReturnsOkPaidAsync()
    {
        // Arrange
        var order = NewOrder(OrderStatus.Expired);
        var losing = new FakeOrderOnHoldRecorder(wins: false);

        // Act
        var result = await Handler(order, onHoldRecorder: losing).Handle(Command(order.OrderCode), CancellationToken.None);

        // Assert
        Assert.Null(result.ErrorCode);
        Assert.Equal("Paid", result.OrderStatus);
        Assert.Empty(losing.Recorded);
    }

    [Fact]
    public async Task Handle_LosesRaceAndOrderNowPaid_ReturnsOkAsync()
    {
        // Arrange
        var order = NewOrder();
        var losing = new FakeOrderPaidRecorder(wins: false);
        var repository = new SwitchingOrderRepository(order);

        // Act
        var result = await new ReceivePaymentHookCommandHandler(new FakePaymentHookAuthenticator(), repository, losing, _onHoldRecorder, _clock)
            .Handle(Command(order.OrderCode), CancellationToken.None);

        // Assert
        Assert.Null(result.ErrorCode);
        Assert.Equal("Paid", result.OrderStatus);
        Assert.Empty(losing.Recorded);
    }

    [Fact]
    public async Task Handle_LosesRaceAndOrderNotPaid_RecordsOnHoldAsync()
    {
        // Arrange
        var order = NewOrder();
        var losing = new FakeOrderPaidRecorder(wins: false);

        // Act
        var result = await Handler(order, losing).Handle(Command(order.OrderCode), CancellationToken.None);

        // Assert
        Assert.Null(result.ErrorCode);
        Assert.Equal("OnHold", result.OrderStatus);
        Assert.Single(_onHoldRecorder.Recorded);
    }

    // Lần đọc đầu thấy Đơn Mới, lần đọc lại (sau khi thua race) thấy Đã thanh toán.
    private sealed class SwitchingOrderRepository(OrderAggregate order) : IOrderRepository
    {
        private int _reads;

        public void Add(OrderAggregate newOrder) => throw new NotSupportedException();

        public Task<OrderAggregate?> FindByIdempotencyKeyAsync(Guid studentId, string idempotencyKey, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<OrderAggregate?> FindByIdAsync(Guid orderId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<OrderAggregate?> FindByOrderCodeAsync(string orderCode, CancellationToken cancellationToken)
        {
            if (++_reads == 2)
            {
                typeof(OrderAggregate).GetProperty(nameof(OrderAggregate.Status))!.SetValue(order, OrderStatus.Paid);
            }

            return Task.FromResult<OrderAggregate?>(order);
        }

        public Task<IReadOnlyCollection<Guid>> FindCourseIdsInActiveOrdersAsync(
            Guid studentId, IReadOnlyCollection<Guid> courseIds, DateTimeOffset now, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
