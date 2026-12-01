using Mediator;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Coupon;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Coupon.Commands.CreateCoupon;

public sealed class CreateCouponCommandHandler(
    ICurrentUser currentUser,
    ICouponRepository couponRepository,
    ICouponReader couponReader,
    ICouponCourseReader courseReader,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : ICommandHandler<CreateCouponCommand, CouponDto>
{
    public async ValueTask<CouponDto> Handle(CreateCouponCommand command, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(RoleNames.Admin))
        {
            throw new ForbiddenException("Chỉ Admin mới được tạo Coupon");
        }

        var now = timeProvider.GetUtcNow();
        CouponRules.EnsureExpiresInFuture(command.ExpiresAt!.Value, now);
        var courseIds = command.CourseIds ?? [];
        await CouponRules.EnsureCodeAvailableAsync(couponRepository, command.Code!, null, cancellationToken);
        await CouponRules.EnsureCoursesExistAsync(courseReader, command.AppliesToAllCourses, courseIds, cancellationToken);
        var coupon = Domain.Coupon.Coupon.Create(
            command.Code, command.DiscountPercent, command.ExpiresAt.Value, command.AppliesToAllCourses, courseIds, now);
        couponRepository.Add(coupon);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await couponReader.FindAsync(coupon.CouponId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy Coupon");
    }
}
