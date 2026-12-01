namespace TeduMarket.Domain.Cart;

/// <summary>Một Khóa học trong Giỏ hàng (tên kỹ thuật nội bộ, không phải khái niệm nghiệp vụ riêng); thuộc Giỏ hàng, không đứng riêng.</summary>
public sealed class CartItem
{
    private CartItem()
    {
    }

    internal CartItem(Guid cartId, Guid courseId, DateTimeOffset addedAt)
    {
        CartId = cartId;
        CourseId = courseId;
        AddedAt = addedAt;
    }

    public Guid CartId { get; private set; }

    public Guid CourseId { get; private set; }

    public DateTimeOffset AddedAt { get; private set; }
}
