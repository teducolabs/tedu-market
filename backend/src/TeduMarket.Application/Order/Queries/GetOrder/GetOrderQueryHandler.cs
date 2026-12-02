using Mediator;
using TeduMarket.Application.Cart;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Identity;

namespace TeduMarket.Application.Order.Queries.GetOrder;

public sealed class GetOrderQueryHandler(ICurrentUser currentUser, IOrderReader orderReader) : IQueryHandler<GetOrderQuery, OrderDto>
{
    public async ValueTask<OrderDto> Handle(GetOrderQuery query, CancellationToken cancellationToken)
    {
        var studentId = CartAccess.RequireStudentId(currentUser, "xem Đơn");
        return await orderReader.FindOwnedAsync(query.OrderId, studentId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy Đơn");
    }
}
