using Mediator;
using TeduMarket.Application.Order;
using TeduMarket.Domain.Order;
using TeduMarket.Domain.Payment;
using OrderAggregate = TeduMarket.Domain.Order.Order;

namespace TeduMarket.Application.Payment.Commands.ReceivePaymentHook;

public sealed class ReceivePaymentHookCommandHandler(
    IPaymentHookAuthenticator authenticator,
    IOrderRepository orderRepository,
    IOrderPaidRecorder recorder,
    IOrderOnHoldRecorder onHoldRecorder,
    TimeProvider timeProvider)
    : ICommandHandler<ReceivePaymentHookCommand, PaymentHookResult>
{
    public async ValueTask<PaymentHookResult> Handle(ReceivePaymentHookCommand command, CancellationToken cancellationToken)
    {
        if (!authenticator.IsValid(command.ApiToken))
        {
            return PaymentHookResult.Failure("INVALID_TOKEN", "Thiếu hoặc sai X-API-Token");
        }

        if (string.IsNullOrWhiteSpace(command.TransferContent) || command.Amount is not > 0
            || command.Amount != decimal.Truncate(command.Amount.Value)
            || command.TransactionReference is { Length: > Domain.Payment.Payment.TransactionReferenceMaxLength })
        {
            return PaymentHookResult.Failure("INVALID_REQUEST", "Cần nội dung chuyển khoản và số tiền nguyên dương");
        }

        var transferContent = TransferContent.From(command.TransferContent);
        var order = await orderRepository.FindByOrderCodeAsync(transferContent, cancellationToken);
        if (order is null)
        {
            return PaymentHookResult.Failure("ORDER_NOT_FOUND", "Không có Đơn nào khớp nội dung chuyển khoản");
        }

        if (order.Status == OrderStatus.Paid)
        {
            return PaymentHookResult.Success(nameof(OrderStatus.Paid));
        }

        var now = timeProvider.GetUtcNow();

        var amountMatches = command.Amount == order.FinalPrice;
        var acceptsPayment = order.CanReceivePaymentAt(now);
        if (!amountMatches || !acceptsPayment)
        {
            return await RecordOnHoldAsync(order, command, transferContent, now, cancellationToken);
        }

        var payment = Domain.Payment.Payment.Create(order.OrderId, command.Amount.Value, transferContent, command.TransactionReference, now);
        var message = OrderPaidPayload.CreateOutboxMessage(order.OrderId, order.StudentId, [.. order.Items.Select(item => item.CourseId)], now);
        if (await recorder.TryRecordPaidAsync(order.OrderId, payment, message, now, cancellationToken))
        {
            return PaymentHookResult.Success(nameof(OrderStatus.Paid));
        }

        // Hook khác hoặc job hết hạn vừa đổi trạng thái Đơn: đã Paid thì gọi trùng, trả 200 không ghi gì; còn lại là tiền về cho Đơn không còn nhận thanh toán.
        var current = await orderRepository.FindByOrderCodeAsync(transferContent, cancellationToken);
        return current?.Status == OrderStatus.Paid
            ? PaymentHookResult.Success(nameof(OrderStatus.Paid))
            : await RecordOnHoldAsync(current ?? order, command, transferContent, now, cancellationToken);
    }

    /// <summary>
    /// Sai số tiền (FR-13) hoặc Đơn không còn nhận thanh toán (FR-53): ghi Payment (kèm Chênh lệch tiền nếu sai số tiền), Đơn sang Đang chờ.
    /// Sai số tiền luôn trả 400 AMOUNT_MISMATCH (sau khi đã ghi), kể cả Đơn đã đóng; đúng số tiền mà Đơn đã đóng thì trả 200 OnHold.
    /// </summary>
    private async Task<PaymentHookResult> RecordOnHoldAsync(
        OrderAggregate order, ReceivePaymentHookCommand command, string transferContent, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var received = command.Amount!.Value;
        var payment = Domain.Payment.Payment.Create(order.OrderId, received, transferContent, command.TransactionReference, now);
        var discrepancy = received == order.FinalPrice
            ? null
            : AmountDiscrepancy.Create(order.OrderId, payment.PaymentId, order.FinalPrice, received, now);
        if (!await onHoldRecorder.TryRecordOnHoldAsync(order.OrderId, payment, discrepancy, cancellationToken))
        {
            // Đơn vừa Paid bởi hook khác: gọi trùng, trả 200 không ghi gì.
            return PaymentHookResult.Success(nameof(OrderStatus.Paid));
        }

        return discrepancy is not null
            ? PaymentHookResult.Failure("AMOUNT_MISMATCH", "Số tiền không khớp tổng Đơn")
            : PaymentHookResult.Success(nameof(OrderStatus.OnHold));
    }
}
