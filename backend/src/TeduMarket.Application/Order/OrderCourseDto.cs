namespace TeduMarket.Application.Order;

/// <summary>Một khóa trong Đơn kèm tên khóa (từ Bản đã duyệt gần nhất), Giá niêm yết và Giá cuối lúc Checkout.</summary>
public sealed record OrderCourseDto(Guid CourseId, string CourseTitle, decimal Price, decimal FinalPrice);
