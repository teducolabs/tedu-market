using Microsoft.EntityFrameworkCore;
using TeduMarket.Domain.Coupon;
using TeduMarket.Infrastructure.Persistence;
using CouponAggregate = TeduMarket.Domain.Coupon.Coupon;

namespace TeduMarket.Infrastructure.Coupon;

internal sealed class CouponRepository(AppDbContext dbContext) : ICouponRepository
{
    public void Add(CouponAggregate coupon) => dbContext.Set<CouponAggregate>().Add(coupon);

    public Task<CouponAggregate?> FindAsync(Guid couponId, CancellationToken cancellationToken) =>
        dbContext.Set<CouponAggregate>().Include(coupon => coupon.Courses).SingleOrDefaultAsync(coupon => coupon.CouponId == couponId, cancellationToken);

    public Task<CouponAggregate?> FindByCodeAsync(string code, CancellationToken cancellationToken)
    {
        var normalizedCode = CouponAggregate.ToNormalizedCode(code);
        return dbContext.Set<CouponAggregate>().Include(coupon => coupon.Courses)
            .SingleOrDefaultAsync(coupon => coupon.Code == normalizedCode, cancellationToken);
    }

    public Task<bool> ExistsWithCodeAsync(string code, Guid? excludedCouponId, CancellationToken cancellationToken)
    {
        var normalizedCode = CouponAggregate.ToNormalizedCode(code);
        return dbContext.Set<CouponAggregate>().AnyAsync(
            coupon => coupon.Code == normalizedCode && coupon.CouponId != excludedCouponId, cancellationToken);
    }

    public void Remove(CouponAggregate coupon) => dbContext.Set<CouponAggregate>().Remove(coupon);
}
