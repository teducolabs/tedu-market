using Mediator;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Coupon;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Coupon.Commands.UpdateCoupon;

public sealed class UpdateCouponCommandHandler(
    ICurrentUser currentUser,
    ICouponRepository couponRepository,
    ICouponReader couponReader,
    ICouponCourseReader courseReader,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : ICommandHandler<UpdateCouponCommand, CouponDto>
{
    public async ValueTask<CouponDto> Handle(UpdateCouponCommand command, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(RoleNames.Admin))
        {
            throw new ForbiddenException("Chỉ Admin mới được sửa Coupon");
        }

        var coupon = await couponRepository.FindAsync(command.CouponId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy Coupon");
        var courseIds = command.CourseIds ?? [];
        await CouponRules.EnsureCodeAvailableAsync(couponRepository, command.Code!, coupon.CouponId, cancellationToken);
        await CouponRules.EnsureCoursesExistAsync(courseReader, command.AppliesToAllCourses, courseIds, cancellationToken);
        coupon.Update(
            command.Code, command.DiscountPercent, command.ExpiresAt!.Value, command.AppliesToAllCourses, courseIds, timeProvider.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await couponReader.FindAsync(coupon.CouponId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy Coupon");
    }
}
