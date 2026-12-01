using Mediator;

namespace TeduMarket.Application.Cart.Commands.AddCourseToCart;

/// <summary>Học viên thêm một Khóa học vào Giỏ hàng của mình (FR-06); khóa đã có Enrollment bị từ chối (FR-30).</summary>
/// <param name="CourseId">Id Khóa học Đã đăng.</param>
public sealed record AddCourseToCartCommand(Guid CourseId) : ICommand<CartDto>;
