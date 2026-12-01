using TeduMarket.Domain.Coupon;

namespace TeduMarket.Application.Cart;

internal static class CartViewBuilder
{
    /// <summary>Dựng giỏ kèm Giá cuối; Coupon đang lưu mà hết hạn, không áp dụng hay không còn tồn tại thì giảm 0 và nêu lý do (FR-07, FR-29).</summary>
    public static async Task<CartDto> BuildAsync(
        Guid studentId,
        Domain.Cart.Cart? cart,
        ICartReader cartReader,
        ICouponRepository couponRepository,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var items = cart is null ? [] : await cartReader.ListItemsAsync(studentId, cancellationToken);
        var listTotal = items.Sum(item => item.Price);
        if (cart?.CouponCode is not { } couponCode)
        {
            return new CartDto(items, null, listTotal, 0, listTotal, null);
        }

        var coupon = await couponRepository.FindByCodeAsync(couponCode, cancellationToken);
        if (coupon is null)
        {
            return Unapplied(items, couponCode, listTotal, "COUPON_NOT_FOUND", "Không tìm thấy Coupon");
        }

        var lines = ToLines(items);
        var issue = coupon.FindIssue(lines, now);
        if (issue is not null)
        {
            return Unapplied(items, couponCode, listTotal, issue.ErrorCode, issue.Message);
        }

        var pricing = coupon.CalculatePricing(lines, now);
        return new CartDto(items, couponCode, pricing.ListTotal, pricing.DiscountAmount, pricing.FinalPrice, null);
    }

    public static IReadOnlyCollection<CouponPriceLine> ToLines(IReadOnlyList<CartItemDto> items) =>
        [.. items.Select(item => new CouponPriceLine(item.CourseId, item.Price))];

    private static CartDto Unapplied(IReadOnlyList<CartItemDto> items, string couponCode, decimal listTotal, string errorCode, string message) =>
        new(items, couponCode, listTotal, 0, listTotal, new CartCouponIssueDto(errorCode, message));
}
