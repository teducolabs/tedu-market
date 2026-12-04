using System.Text.Json;
using Microsoft.Extensions.Time.Testing;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Order;
using TeduMarket.Application.Order.Commands.ResolveOrder;
using TeduMarket.Application.Tests.Instructor;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Identity;
using TeduMarket.Domain.Order;
using TeduMarket.Domain.Outbox;
using OrderAggregate = TeduMarket.Domain.Order.Order;

namespace TeduMarket.Application.Tests.Order;

internal sealed class FakeOrderResolutionRecorder(bool wins = true) : IOrderResolutionRecorder
{
    public List<(OrderResolution Resolution, OutboxMessage? PaidMessage)> Recorded { get; } = [];

    public Task<bool> TryRecordAsync(OrderAggregate order, OrderResolution resolution, OutboxMessage? paidMessage, CancellationToken cancellationToken)
    {
        if (wins)
        {
            Recorded.Add((resolution, paidMessage));
        }

        return Task.FromResult(wins);
    }
}

[Trait("Category", "Unit")]
public sealed class ResolveOrderCommandHandlerTests
{
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 2, 9, 0, 0, TimeSpan.Zero));
    private readonly Guid _adminId = Guid.NewGuid();
    private readonly Guid _studentId = Guid.NewGuid();
    private readonly Guid _courseA = Guid.NewGuid();
    private readonly Guid _courseB = Guid.NewGuid();
    private readonly FakeOrderResolutionRecorder _recorder = new();

    private OrderAggregate NewOrder(OrderStatus status)
    {
        var order = OrderAggregate.Create(
            _studentId, "key-1", null, [new OrderLine(_courseA, 100_000m, 100_000m), new OrderLine(_courseB, 50_000m, 50_000m)], _clock.GetUtcNow());
        typeof(OrderAggregate).GetProperty(nameof(OrderAggregate.Status))!.SetValue(order, status);
        return order;
    }

    private ResolveOrderCommandHandler Handler(OrderAggregate? order, string role = RoleNames.Admin, FakeOrderResolutionRecorder? recorder = null) =>
        new(
            new FakeCurrentUser(role, _adminId),
            order is null ? new FakeOrderRepository() : new FakeOrderRepository(order),
            recorder ?? _recorder,
            _clock);

    [Fact]
    public async Task Handle_OnHoldOrderToPaid_RecordsResolutionAndOrderPaidMessageAsync()
    {
        // Arrange
        var order = NewOrder(OrderStatus.OnHold);

        // Act
        var result = await Handler(order).Handle(new ResolveOrderCommand(order.OrderId, "Paid"), CancellationToken.None);

        // Assert
        var (resolution, message) = Assert.Single(_recorder.Recorded);
        Assert.Equal(_adminId, resolution.ResolvedByUserId);
        Assert.Equal(OrderStatus.OnHold, resolution.PreviousStatus);
        Assert.Equal(OrderStatus.Paid, resolution.Status);
        Assert.NotNull(message);
        Assert.Equal(OrderPaidPayload.MessageType, message.Type);
        var payload = JsonSerializer.Deserialize<OrderPaidPayload>(message.Payload)!;
        Assert.Equal(order.OrderId, payload.OrderId);
        Assert.Equal(_studentId, payload.StudentId);
        Assert.Equivalent(new[] { _courseA, _courseB }, payload.CourseIds);
        Assert.Equal(("OnHold", "Paid", _adminId), (result.PreviousStatus, result.Status, result.ResolvedByUserId));
    }

    [Fact]
    public async Task Handle_PaidOrderToCancelled_RecordsResolutionWithoutOutboxMessageAsync()
    {
        // Arrange
        var order = NewOrder(OrderStatus.Paid);

        // Act
        var result = await Handler(order).Handle(new ResolveOrderCommand(order.OrderId, "Cancelled"), CancellationToken.None);

        // Assert
        var (resolution, message) = Assert.Single(_recorder.Recorded);
        Assert.Equal(OrderStatus.Paid, resolution.PreviousStatus);
        Assert.Equal(OrderStatus.Cancelled, resolution.Status);
        Assert.Null(message);
        Assert.Equal("Cancelled", result.Status);
    }

    [Theory]
    [InlineData(RoleNames.Student)]
    [InlineData(RoleNames.Instructor)]
    public async Task Handle_CallerNotAdmin_ThrowsForbiddenAsync(string role)
    {
        // Arrange
        var order = NewOrder(OrderStatus.OnHold);

        // Act
        var act = async () => await Handler(order, role).Handle(new ResolveOrderCommand(order.OrderId, "Paid"), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(act);
        Assert.Empty(_recorder.Recorded);
    }

    [Fact]
    public async Task Handle_UnknownOrder_ThrowsNotFoundAsync()
    {
        // Act
        var act = async () => await Handler(null).Handle(new ResolveOrderCommand(Guid.NewGuid(), "Paid"), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);
    }

    [Fact]
    public async Task Handle_OrderAlreadyInTargetStatus_ThrowsAsync()
    {
        // Arrange
        var order = NewOrder(OrderStatus.Paid);

        // Act
        var act = async () => await Handler(order).Handle(new ResolveOrderCommand(order.OrderId, "Paid"), CancellationToken.None);

        // Assert
        var error = await Assert.ThrowsAsync<DomainException>(act);
        Assert.Equal("ORDER_STATUS_UNCHANGED", error.ErrorCode);
        Assert.Empty(_recorder.Recorded);
    }

    [Fact]
    public async Task Handle_OrderChangedByHookMeanwhile_ThrowsOrderStatusChangedAsync()
    {
        // Arrange
        var order = NewOrder(OrderStatus.Expired);

        // Act
        var act = async () => await Handler(order, recorder: new FakeOrderResolutionRecorder(wins: false))
            .Handle(new ResolveOrderCommand(order.OrderId, "Cancelled"), CancellationToken.None);

        // Assert
        var error = await Assert.ThrowsAsync<DomainException>(act);
        Assert.Equal("ORDER_STATUS_CHANGED", error.ErrorCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("OnHold")]
    [InlineData("paid")]
    public void Validate_StatusNotPaidOrCancelled_Fails(string? status)
    {
        // Act
        var result = new ResolveOrderCommandValidator().Validate(new ResolveOrderCommand(Guid.NewGuid(), status));

        // Assert
        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("Paid")]
    [InlineData("Cancelled")]
    public void Validate_PaidOrCancelled_Passes(string status)
    {
        // Act
        var result = new ResolveOrderCommandValidator().Validate(new ResolveOrderCommand(Guid.NewGuid(), status));

        // Assert
        Assert.True(result.IsValid);
    }
}
