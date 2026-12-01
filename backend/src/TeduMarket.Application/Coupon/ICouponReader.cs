namespace TeduMarket.Application.Coupon;

/// <summary>Cổng đọc phía Application; Infrastructure cài đặt bằng Dapper.</summary>
public interface ICouponReader
{
    /// <summary>Mọi Coupon kèm Khóa học áp dụng, mới tạo trước.</summary>
    Task<IReadOnlyList<CouponDto>> ListAsync(CancellationToken cancellationToken);

    Task<CouponDto?> FindAsync(Guid couponId, CancellationToken cancellationToken);
}
