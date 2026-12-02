namespace TeduMarket.Domain.Cart;

/// <summary>Giỏ hàng của một Học viên (mỗi Học viên 1 giỏ): các Khóa học định mua và Mã Coupon đang áp (FR-06, FR-07, FR-29).</summary>
public sealed class Cart
{
    private readonly List<CartItem> _items = [];

    private Cart()
    {
    }

    public Guid CartId { get; private set; }

    /// <summary>Id người dùng của Học viên sở hữu giỏ; không đổi sau khi tạo.</summary>
    public Guid StudentId { get; private set; }

    /// <summary>Mã Coupon đã chuẩn hóa viết hoa đang áp; <c>null</c> khi chưa áp. Chỉ lưu mã, hiệu lực tính lại mỗi lần đọc.</summary>
    public string? CouponCode { get; private set; }

    public IReadOnlyCollection<CartItem> Items => _items;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? UpdatedAt { get; private set; }

    public static Cart Create(Guid studentId, DateTimeOffset createdAt)
    {
        if (studentId == Guid.Empty)
        {
            throw new Common.DomainException("INVALID_CART", "Giỏ hàng phải thuộc một Học viên");
        }

        return new Cart { CartId = Guid.CreateVersion7(), StudentId = studentId, CreatedAt = createdAt };
    }

    public bool Contains(Guid courseId) => _items.Exists(item => item.CourseId == courseId);

    /// <summary>Thêm Khóa học; đã có trong giỏ thì giữ nguyên. Trả <c>true</c> khi giỏ thay đổi.</summary>
    public bool AddCourse(Guid courseId, DateTimeOffset now)
    {
        if (courseId == Guid.Empty)
        {
            throw new Common.DomainException("INVALID_CART", "Khóa học không hợp lệ");
        }

        if (Contains(courseId))
        {
            return false;
        }

        _items.Add(new CartItem(CartId, courseId, now));
        UpdatedAt = now;
        return true;
    }

    /// <summary>Xóa Khóa học khỏi giỏ; không có trong giỏ thì giữ nguyên. Giỏ trống thì bỏ luôn Coupon. Trả <c>true</c> khi giỏ thay đổi.</summary>
    public bool RemoveCourse(Guid courseId, DateTimeOffset now)
    {
        if (_items.RemoveAll(item => item.CourseId == courseId) == 0)
        {
            return false;
        }

        if (_items.Count == 0)
        {
            CouponCode = null;
        }

        UpdatedAt = now;
        return true;
    }

    /// <summary>Làm trống giỏ và bỏ Coupon sau khi Checkout đã chuyển giỏ thành Đơn (FR-08).</summary>
    public void Clear(DateTimeOffset now)
    {
        _items.Clear();
        CouponCode = null;
        UpdatedAt = now;
    }

    public void ApplyCoupon(string couponCode, DateTimeOffset now)
    {
        CouponCode = Coupon.Coupon.ToNormalizedCode(couponCode);
        UpdatedAt = now;
    }

    public void RemoveCoupon(DateTimeOffset now)
    {
        CouponCode = null;
        UpdatedAt = now;
    }
}
