namespace TeduMarket.Domain.Revenue;

/// <summary>Trạng thái Khoản chia: ghi nhận ở <see cref="PendingShare"/> (T60), Admin Duyệt Khoản chia thì sang <see cref="ApprovedShare"/> (T61).</summary>
public enum RevenueShareStatus
{
    /// <summary>Khoản chia chờ duyệt: mới ghi nhận, chờ Admin duyệt (FR-38).</summary>
    PendingShare,

    /// <summary>Khoản chia đã duyệt: được tính vào Số dư của Instructor (FR-47).</summary>
    ApprovedShare,
}
