using Mediator;

namespace TeduMarket.Application.Cart.Commands.ApplyCartCoupon;

/// <summary>Học viên nhập Mã Coupon ở Giỏ hàng; áp được thì Giá cuối tính lại, không thì trả lỗi rõ lý do và giỏ giữ nguyên (FR-07).</summary>
/// <param name="Code">Mã Coupon (không phân biệt hoa thường).</param>
public sealed record ApplyCartCouponCommand(string? Code) : ICommand<CartDto>;
