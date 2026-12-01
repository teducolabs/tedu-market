using Mediator;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Coupon;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Coupon.Commands.DeleteCoupon;

public sealed class DeleteCouponCommandHandler(
    ICurrentUser currentUser,
    ICouponRepository couponRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<DeleteCouponCommand>
{
    public async ValueTask<Unit> Handle(DeleteCouponCommand command, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(RoleNames.Admin))
        {
            throw new ForbiddenException("Chỉ Admin mới được xóa Coupon");
        }

        var coupon = await couponRepository.FindAsync(command.CouponId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy Coupon");
        couponRepository.Remove(coupon);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
