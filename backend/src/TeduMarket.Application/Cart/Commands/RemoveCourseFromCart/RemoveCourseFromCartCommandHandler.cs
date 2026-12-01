using Mediator;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Cart;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Coupon;

namespace TeduMarket.Application.Cart.Commands.RemoveCourseFromCart;

public sealed class RemoveCourseFromCartCommandHandler(
    ICurrentUser currentUser,
    ICartRepository cartRepository,
    ICartReader cartReader,
    ICouponRepository couponRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : ICommandHandler<RemoveCourseFromCartCommand, CartDto>
{
    public async ValueTask<CartDto> Handle(RemoveCourseFromCartCommand command, CancellationToken cancellationToken)
    {
        var studentId = CartAccess.RequireStudentId(currentUser, "xóa khóa khỏi Giỏ hàng");
        var now = timeProvider.GetUtcNow();
        var cart = await cartRepository.FindByStudentAsync(studentId, cancellationToken);
        if (cart is not null && cart.RemoveCourse(command.CourseId, now))
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return await CartViewBuilder.BuildAsync(studentId, cart, cartReader, couponRepository, now, cancellationToken);
    }
}
