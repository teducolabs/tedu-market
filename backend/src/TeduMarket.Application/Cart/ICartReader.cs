namespace TeduMarket.Application.Cart;

/// <summary>Cổng đọc phía Application cho Giỏ hàng; Infrastructure cài đặt bằng Dapper (đọc Khóa học chỉ đọc, architecture §3).</summary>
public interface ICartReader
{
    /// <summary>Các khóa trong giỏ của Học viên, mới thêm trước; nội dung và Giá từ Bản đã duyệt gần nhất.</summary>
    Task<IReadOnlyList<CartItemDto>> ListItemsAsync(Guid studentId, CancellationToken cancellationToken);

    /// <summary>Khóa học có tồn tại và đang Đã đăng không (chỉ khóa Đã đăng mới thêm được vào giỏ).</summary>
    Task<bool> IsPublishedAsync(Guid courseId, CancellationToken cancellationToken);
}
