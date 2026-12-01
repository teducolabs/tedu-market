using Mediator;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Cart;
using TeduMarket.Domain.Coupon;

namespace TeduMarket.Application.Cart.Queries.GetCart;

public sealed class GetCartQueryHandler(
    ICurrentUser currentUser,
    ICartRepository cartRepository,
    ICartReader cartReader,
    ICouponRepository couponRepository,
    TimeProvider timeProvider)
    : IQueryHandler<GetCartQuery, CartDto>
{
    public async ValueTask<CartDto> Handle(GetCartQuery query, CancellationToken cancellationToken)
    {
        var studentId = CartAccess.RequireStudentId(currentUser, "xem Giỏ hàng");
        var cart = await cartRepository.FindByStudentAsync(studentId, cancellationToken);
        return await CartViewBuilder.BuildAsync(studentId, cart, cartReader, couponRepository, timeProvider.GetUtcNow(), cancellationToken);
    }
}
