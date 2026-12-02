using Mediator;
using TeduMarket.Application.Order;
using TeduMarket.Domain.Order;
using TeduMarket.Domain.Payment;

namespace TeduMarket.Application.Payment.Commands.ReceivePaymentHook;

public sealed class ReceivePaymentHookCommandHandler(
    IPaymentHookAuthenticator authenticator,
    IOrderRepository orderRepository,
    IOrderPaidRecorder recorder,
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

        // TODO(T49): ghi Payment và AmountDiscrepancy, đưa Đơn sang Đang chờ khi sai số tiền hoặc Đơn Hết hạn/Đã hủy/Mới quá hạn.
        if (command.Amount != order.FinalPrice)
        {
            return PaymentHookResult.Failure("AMOUNT_MISMATCH", "Số tiền không khớp tổng Đơn");
        }

        if (!order.CanReceivePaymentAt(now))
        {
            return PaymentHookResult.Failure("INVALID_REQUEST", "Đơn không còn nhận thanh toán");
        }

        var payment = Domain.Payment.Payment.Create(order.OrderId, command.Amount.Value, transferContent, command.TransactionReference, now);
        var message = OrderPaidPayload.CreateOutboxMessage(order.OrderId, order.StudentId, [.. order.Items.Select(item => item.CourseId)], now);
        if (await recorder.TryRecordPaidAsync(order.OrderId, payment, message, now, cancellationToken))
        {
            return PaymentHookResult.Success(nameof(OrderStatus.Paid));
        }

        // Hook khác hoặc job hết hạn vừa đổi trạng thái Đơn: đã Paid thì gọi trùng, trả 200 không ghi gì.
        var current = await orderRepository.FindByOrderCodeAsync(transferContent, cancellationToken);
        return current?.Status == OrderStatus.Paid
            ? PaymentHookResult.Success(nameof(OrderStatus.Paid))
            : PaymentHookResult.Failure("INVALID_REQUEST", "Đơn không còn nhận thanh toán");
    }
}
