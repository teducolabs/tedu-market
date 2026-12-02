using Mediator;
using TeduMarket.Application.Cart;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Identity;
using TeduMarket.Application.Order;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Order;
using TeduMarket.Domain.Payment;

namespace TeduMarket.Application.Payment.Queries.GetOrderPayment;

public sealed class GetOrderPaymentQueryHandler(
    ICurrentUser currentUser,
    IOrderReader orderReader,
    IPaymentAccountProvider accountProvider,
    TimeProvider timeProvider)
    : IQueryHandler<GetOrderPaymentQuery, OrderPaymentDto>
{
    public async ValueTask<OrderPaymentDto> Handle(GetOrderPaymentQuery query, CancellationToken cancellationToken)
    {
        var studentId = CartAccess.RequireStudentId(currentUser, "Thanh toán");
        var order = await orderReader.FindOwnedAsync(query.OrderId, studentId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy Đơn");
        if (order.Status != nameof(OrderStatus.New) || order.ExpiresAt <= timeProvider.GetUtcNow())
        {
            throw new DomainException("ORDER_NOT_PAYABLE", "Đơn không còn ở trạng thái chờ thanh toán");
        }

        var account = accountProvider.GetAccount();
        var transferContent = TransferContent.From(order.OrderCode);
        return new OrderPaymentDto(
            order.OrderId,
            order.OrderCode,
            order.FinalPrice,
            transferContent,
            VietQrPayload.Build(account.BankBin, account.AccountNumber, order.FinalPrice, transferContent),
            account.BankBin,
            account.AccountNumber,
            account.AccountName,
            order.ExpiresAt);
    }
}
