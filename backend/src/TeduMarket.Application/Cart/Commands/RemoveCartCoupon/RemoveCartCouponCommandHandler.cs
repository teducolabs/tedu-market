using Mediator;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Cart;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Coupon;

namespace TeduMarket.Application.Cart.Commands.RemoveCartCoupon;

public sealed class RemoveCartCouponCommandHandler(
    ICurrentUser currentUser,
    ICartRepository cartRepository,
    ICartReader cartReader,
    ICouponRepository couponRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : ICommandHandler<RemoveCartCouponCommand, CartDto>
{
    public async ValueTask<CartDto> Handle(RemoveCartCouponCommand command, CancellationToken cancellationToken)
    {
        var studentId = CartAccess.RequireStudentId(currentUser, "bỏ Coupon");
        var now = timeProvider.GetUtcNow();
        var cart = await cartRepository.FindByStudentAsync(studentId, cancellationToken);
        if (cart?.CouponCode is not null)
        {
            cart.RemoveCoupon(now);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return await CartViewBuilder.BuildAsync(studentId, cart, cartReader, couponRepository, now, cancellationToken);
    }
}
