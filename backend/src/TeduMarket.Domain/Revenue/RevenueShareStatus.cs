namespace TeduMarket.Domain.Revenue;

/// <summary>Trạng thái Khoản chia; T60 chỉ ghi <see cref="PendingShare"/>, T61 thêm trạng thái đã duyệt.</summary>
public enum RevenueShareStatus
{
    /// <summary>Khoản chia chờ duyệt: mới ghi nhận, chờ Admin duyệt (FR-38).</summary>
    PendingShare,
}
