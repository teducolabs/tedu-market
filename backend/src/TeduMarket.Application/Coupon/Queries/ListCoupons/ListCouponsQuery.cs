using Mediator;

namespace TeduMarket.Application.Coupon.Queries.ListCoupons;

/// <summary>Danh sách Coupon cho Admin quản lý (FR-31).</summary>
public sealed record ListCouponsQuery : IQuery<IReadOnlyList<CouponDto>>;
