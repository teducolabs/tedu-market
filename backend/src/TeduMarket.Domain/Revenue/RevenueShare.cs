using TeduMarket.Domain.Common;

namespace TeduMarket.Domain.Revenue;

/// <summary>Khoản chia: phần doanh thu của Instructor cho một Khóa học trong một Đơn Đã thanh toán; mỗi cặp (Đơn, Khóa học) có tối đa một Khoản chia (FR-38).</summary>
public sealed class RevenueShare
{
    public const int ShareRateMinimum = 0;
    public const int ShareRateMaximum = 100;

    private RevenueShare()
    {
    }

    public Guid RevenueShareId { get; private set; }

    public Guid OrderId { get; private set; }

    public Guid CourseId { get; private set; }

    /// <summary>Id Hồ sơ Instructor sở hữu khóa lúc Đơn Đã thanh toán.</summary>
    public Guid InstructorProfileId { get; private set; }

    /// <summary>Số tiền Instructor được chia (đồng): Giá cuối của khóa × tỷ lệ, làm tròn xuống đồng.</summary>
    public decimal Amount { get; private set; }

    /// <summary>Tỷ lệ chia (%) đã sao chép vào Đơn lúc Đã thanh toán, số nguyên 0-100.</summary>
    public int ShareRate { get; private set; }

    public RevenueShareStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Thời điểm Admin Duyệt Khoản chia; trống khi còn chờ duyệt.</summary>
    public DateTimeOffset? ApprovedAt { get; private set; }

    /// <summary>Admin đã Duyệt Khoản chia; trống khi còn chờ duyệt.</summary>
    public Guid? ApprovedByUserId { get; private set; }

    public static RevenueShare Create(
        Guid orderId, Guid courseId, Guid instructorProfileId, decimal finalPrice, int shareRate, DateTimeOffset createdAt)
    {
        if (orderId == Guid.Empty || courseId == Guid.Empty || instructorProfileId == Guid.Empty)
        {
            throw new DomainException("INVALID_REVENUE_SHARE", "Khoản chia cần Đơn, Khóa học và Hồ sơ Instructor");
        }

        return new RevenueShare
        {
            RevenueShareId = Guid.CreateVersion7(),
            OrderId = orderId,
            CourseId = courseId,
            InstructorProfileId = instructorProfileId,
            Amount = CalculateAmount(finalPrice, shareRate),
            ShareRate = shareRate,
            Status = RevenueShareStatus.PendingShare,
            CreatedAt = createdAt,
        };
    }

    /// <summary>Giá cuối × tỷ lệ (%), làm tròn xuống đồng.</summary>
    public static decimal CalculateAmount(decimal finalPrice, int shareRate)
    {
        if (finalPrice < 0)
        {
            throw new DomainException("INVALID_REVENUE_SHARE", "Giá cuối không được âm");
        }

        if (shareRate is < ShareRateMinimum or > ShareRateMaximum)
        {
            throw new DomainException("INVALID_REVENUE_SHARE", $"Tỷ lệ chia phải là số nguyên từ {ShareRateMinimum} đến {ShareRateMaximum}");
        }

        return decimal.Floor(finalPrice * shareRate / 100m);
    }
}
