namespace TeduMarket.Domain.Coupon;

public interface ICouponRepository
{
    void Add(Coupon coupon);

    /// <summary>Tìm Coupon kèm các Khóa học áp dụng để sửa.</summary>
    Task<Coupon?> FindAsync(Guid couponId, CancellationToken cancellationToken);

    /// <summary>Có Coupon nào khác <paramref name="excludedCouponId"/> trùng Mã Coupon (không phân biệt hoa thường) không.</summary>
    Task<bool> ExistsWithCodeAsync(string code, Guid? excludedCouponId, CancellationToken cancellationToken);

    void Remove(Coupon coupon);
}
