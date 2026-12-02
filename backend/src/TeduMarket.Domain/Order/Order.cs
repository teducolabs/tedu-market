using System.Security.Cryptography;

namespace TeduMarket.Domain.Order;

/// <summary>Đơn mua một hay nhiều Khóa học của một Học viên, tạo bởi Checkout ở trạng thái Mới và còn hạn 15 phút (FR-08, FR-09).</summary>
public sealed class Order
{
    public const int OrderCodeLength = 10;
    public const int IdempotencyKeyMaxLength = 100;
    public static readonly TimeSpan PaymentWindow = TimeSpan.FromMinutes(15);

    /// <summary>Đơn Hết hạn mà Admin chưa xử lý sau khoảng này (tính từ <see cref="ExpiresAt"/>) thì tự Đã hủy (FR-52).</summary>
    public static readonly TimeSpan ExpiredGracePeriod = TimeSpan.FromHours(1);

    // Bỏ các ký tự dễ nhầm (0/O, 1/I) để Học viên và Admin đọc mã đơn không sai.
    private const string _orderCodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private readonly List<OrderItem> _items = [];

    private Order()
    {
    }

    public Guid OrderId { get; private set; }

    /// <summary>Mã đơn hiển thị cho Học viên và Admin; duy nhất.</summary>
    public string OrderCode { get; private set; } = string.Empty;

    /// <summary>Id người dùng của Học viên mua; không đổi sau khi tạo.</summary>
    public Guid StudentId { get; private set; }

    public OrderStatus Status { get; private set; }

    /// <summary>Mã Coupon đã áp lúc Checkout (viết hoa); <c>null</c> khi không áp.</summary>
    public string? CouponCode { get; private set; }

    public decimal ListTotal { get; private set; }

    public decimal DiscountAmount { get; private set; }

    public decimal FinalPrice { get; private set; }

    /// <summary>Khóa idempotency Học viên gửi lúc Checkout; cùng khóa chỉ tạo đúng 1 Đơn (FR-09).</summary>
    public string IdempotencyKey { get; private set; } = string.Empty;

    public IReadOnlyCollection<OrderItem> Items => _items;

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Hết thời điểm này mà chưa thanh toán thì Đơn Hết hạn.</summary>
    public DateTimeOffset ExpiresAt { get; private set; }

    public static Order Create(Guid studentId, string idempotencyKey, string? couponCode, IReadOnlyCollection<OrderLine> lines, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(lines);
        if (studentId == Guid.Empty)
        {
            throw new Common.DomainException("INVALID_ORDER", "Đơn phải thuộc một Học viên");
        }

        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > IdempotencyKeyMaxLength)
        {
            throw new Common.DomainException("INVALID_ORDER", "Khóa idempotency không hợp lệ");
        }

        if (lines.Count == 0 || lines.Select(line => line.CourseId).Distinct().Count() != lines.Count || lines.Any(IsInvalid))
        {
            throw new Common.DomainException("INVALID_ORDER", "Đơn cần ít nhất 1 khóa, không trùng và có giá hợp lệ");
        }

        var order = new Order
        {
            OrderId = Guid.CreateVersion7(),
            OrderCode = GenerateOrderCode(),
            StudentId = studentId,
            Status = OrderStatus.New,
            CouponCode = couponCode,
            ListTotal = lines.Sum(line => line.Price),
            FinalPrice = lines.Sum(line => line.FinalPrice),
            IdempotencyKey = idempotencyKey,
            CreatedAt = now,
            ExpiresAt = now + PaymentWindow,
        };
        order.DiscountAmount = order.ListTotal - order.FinalPrice;
        order._items.AddRange(lines.Select(line => new OrderItem(order.OrderId, line)));
        return order;
    }

    /// <summary>Đơn còn giữ chỗ các khóa của nó: Đang chờ, hoặc Mới còn hạn (FR-30).</summary>
    public bool IsActiveAt(DateTimeOffset now) =>
        Status == OrderStatus.OnHold || (Status == OrderStatus.New && now < ExpiresAt);

    /// <summary>Đơn nhận được tiền để Đã thanh toán: Đang chờ, hoặc Mới còn hạn (FR-12).</summary>
    public bool CanReceivePaymentAt(DateTimeOffset now) => IsActiveAt(now);

    private static bool IsInvalid(OrderLine line) =>
        line.CourseId == Guid.Empty || line.Price < 0 || line.FinalPrice < 0 || line.FinalPrice > line.Price;

    private static string GenerateOrderCode() =>
        string.Create(OrderCodeLength, 0, static (span, _) =>
        {
            for (var i = 0; i < span.Length; i++)
            {
                span[i] = _orderCodeAlphabet[RandomNumberGenerator.GetInt32(_orderCodeAlphabet.Length)];
            }
        });
}
