using Mediator;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Coupon.Queries.ListCoupons;

public sealed class ListCouponsQueryHandler(ICurrentUser currentUser, ICouponReader couponReader)
    : IQueryHandler<ListCouponsQuery, IReadOnlyList<CouponDto>>
{
    public async ValueTask<IReadOnlyList<CouponDto>> Handle(ListCouponsQuery query, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(RoleNames.Admin))
        {
            throw new ForbiddenException("Chỉ Admin mới được xem danh sách Coupon");
        }

        return await couponReader.ListAsync(cancellationToken);
    }
}
