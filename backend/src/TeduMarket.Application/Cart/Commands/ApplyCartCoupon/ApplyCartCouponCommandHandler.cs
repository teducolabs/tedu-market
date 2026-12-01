using Mediator;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Cart;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Coupon;

namespace TeduMarket.Application.Cart.Commands.ApplyCartCoupon;

public sealed class ApplyCartCouponCommandHandler(
    ICurrentUser currentUser,
    ICartRepository cartRepository,
    ICartReader cartReader,
    ICouponRepository couponRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : ICommandHandler<ApplyCartCouponCommand, CartDto>
{
    public async ValueTask<CartDto> Handle(ApplyCartCouponCommand command, CancellationToken cancellationToken)
    {
        var studentId = CartAccess.RequireStudentId(currentUser, "áp Coupon");
        var now = timeProvider.GetUtcNow();
        var coupon = await couponRepository.FindByCodeAsync(command.Code!, cancellationToken)
            ?? throw new DomainException("COUPON_NOT_FOUND", "Không tìm thấy Coupon");
        var cart = await cartRepository.FindByStudentAsync(studentId, cancellationToken);
        var items = cart is null ? [] : await cartReader.ListItemsAsync(studentId, cancellationToken);
        // Giỏ chưa có hoặc trống không có khóa nào được áp dụng nên CalculatePricing đã ném COUPON_NOT_APPLICABLE: tới đây cart khác null.
        _ = coupon.CalculatePricing(CartViewBuilder.ToLines(items), now);
        cart!.ApplyCoupon(coupon.Code, now);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await CartViewBuilder.BuildAsync(studentId, cart, cartReader, couponRepository, now, cancellationToken);
    }
}
