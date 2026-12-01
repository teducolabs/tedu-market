using Mediator;

namespace TeduMarket.Application.Cart.Commands.RemoveCourseFromCart;

/// <summary>Học viên xóa một khóa khỏi Giỏ hàng của mình; Giá cuối tính lại (FR-29).</summary>
/// <param name="CourseId">Id Khóa học cần xóa; không có trong giỏ thì giỏ giữ nguyên.</param>
public sealed record RemoveCourseFromCartCommand(Guid CourseId) : ICommand<CartDto>;
