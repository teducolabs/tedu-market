using TeduMarket.Application.Coupon;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Coupon;

namespace TeduMarket.Application.Tests.Coupon;

internal sealed class FakeCouponCurrentUser(string role) : ICurrentUser
{
    public Guid? UserId { get; } = Guid.NewGuid();

    public bool IsInRole(string roleName) => roleName == role;
}

internal sealed class FakeCouponRepository(Domain.Coupon.Coupon? existing = null, bool codeTaken = false) : ICouponRepository
{
    public List<Domain.Coupon.Coupon> Added { get; } = [];

    public List<Domain.Coupon.Coupon> Removed { get; } = [];

    public string? CodeSeen { get; private set; }

    public Guid? ExcludedIdSeen { get; private set; }

    public void Add(Domain.Coupon.Coupon coupon) => Added.Add(coupon);

    public Task<Domain.Coupon.Coupon?> FindAsync(Guid couponId, CancellationToken cancellationToken) => Task.FromResult(existing);

    public Task<Domain.Coupon.Coupon?> FindByCodeAsync(string code, CancellationToken cancellationToken) => Task.FromResult(existing);

    public Task<bool> ExistsWithCodeAsync(string code, Guid? excludedCouponId, CancellationToken cancellationToken)
    {
        CodeSeen = code;
        ExcludedIdSeen = excludedCouponId;
        return Task.FromResult(codeTaken);
    }

    public void Remove(Domain.Coupon.Coupon coupon) => Removed.Add(coupon);
}

internal sealed class FakeCouponUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveCount++;
        return Task.FromResult(1);
    }
}

internal sealed class FakeCouponReader(IReadOnlyList<CouponDto>? coupons = null) : ICouponReader
{
    public Task<IReadOnlyList<CouponDto>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult(coupons ?? []);

    public Task<CouponDto?> FindAsync(Guid couponId, CancellationToken cancellationToken) =>
        Task.FromResult<CouponDto?>(coupons?.FirstOrDefault(coupon => coupon.CouponId == couponId)
            ?? new CouponDto(couponId, "FOUND", 10, DateTimeOffset.UnixEpoch, true, []));
}

internal sealed class FakeCouponCourseReader(params Guid[] missingIds) : ICouponCourseReader
{
    public Task<IReadOnlyList<Guid>> FindMissingCourseIdsAsync(IReadOnlyCollection<Guid> courseIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Guid>>([.. courseIds.Where(missingIds.Contains)]);
}
