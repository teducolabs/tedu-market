using TeduMarket.Application.Cart;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Cart;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Coupon;
using CartAggregate = TeduMarket.Domain.Cart.Cart;
using CouponAggregate = TeduMarket.Domain.Coupon.Coupon;

namespace TeduMarket.Application.Tests.Cart;

internal sealed class FakeCartUser(string? role, Guid? userId = null) : ICurrentUser
{
    public Guid? UserId { get; } = role is null ? null : userId ?? Guid.NewGuid();

    public bool IsInRole(string roleName) => roleName == role;
}

internal sealed class FakeCartRepository(CartAggregate? existing = null) : ICartRepository
{
    public List<CartAggregate> Added { get; } = [];

    public Guid? StudentIdSeen { get; private set; }

    /// <summary>Giỏ hiện có: giỏ truyền vào hoặc giỏ Handler vừa tạo.</summary>
    public CartAggregate? Current => existing ?? Added.FirstOrDefault();

    public void Add(CartAggregate cart) => Added.Add(cart);

    public Task<CartAggregate?> FindByStudentAsync(Guid studentId, CancellationToken cancellationToken)
    {
        StudentIdSeen = studentId;
        return Task.FromResult(Current);
    }
}

/// <summary>Đọc giỏ giả: trả khóa đang nằm trong giỏ của <paramref name="repository"/>, Giá tra từ <paramref name="prices"/> (Id khóa → Giá).</summary>
internal sealed class FakeCartReader(FakeCartRepository repository, Dictionary<Guid, decimal>? prices = null, params Guid[] publishedIds) : ICartReader
{
    public Task<IReadOnlyList<CartItemDto>> ListItemsAsync(Guid studentId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CartItemDto>>(
            [
                .. (repository.Current?.Items ?? [])
                    .Select(item => new CartItemDto(item.CourseId, "Khóa học", "khoa-hoc", (prices ?? [])[item.CourseId], null, null)),
            ]);

    public Task<bool> IsPublishedAsync(Guid courseId, CancellationToken cancellationToken) =>
        Task.FromResult(publishedIds.Contains(courseId));
}

internal sealed class FakeCartEnrollmentReader(params Guid[] ownedCourseIds) : Application.Enrollment.IEnrollmentReader
{
    public Task<bool> ExistsAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken) =>
        Task.FromResult(ownedCourseIds.Contains(courseId));

    public Task<bool> HasAnyForCourseAsync(Guid courseId, CancellationToken cancellationToken) =>
        Task.FromResult(ownedCourseIds.Contains(courseId));

    public Task<IReadOnlyList<Application.Enrollment.MyCourseDto>> ListMyCoursesAsync(Guid studentId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Application.Enrollment.MyCourseDto>>([]);
}

internal sealed class FakeCartCouponRepository(CouponAggregate? coupon = null) : ICouponRepository
{
    public void Add(CouponAggregate coupon1) => throw new NotSupportedException();

    public Task<CouponAggregate?> FindAsync(Guid couponId, CancellationToken cancellationToken) => Task.FromResult(coupon);

    public Task<CouponAggregate?> FindByCodeAsync(string code, CancellationToken cancellationToken) => Task.FromResult(coupon);

    public Task<bool> ExistsWithCodeAsync(string code, Guid? excludedCouponId, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public void Remove(CouponAggregate coupon1) => throw new NotSupportedException();
}

internal sealed class FakeCartUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveCount++;
        return Task.FromResult(1);
    }
}
