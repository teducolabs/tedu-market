namespace TeduMarket.Application.Revenue;

/// <summary>Kết quả Duyệt Khoản chia: Số dư mới của Instructor sau khi cộng Khoản chia đã duyệt (FR-47).</summary>
public sealed record RevenueShareApprovalDto(
    Guid RevenueShareId, Guid InstructorProfileId, decimal Amount, decimal Balance, DateTimeOffset ApprovedAt);
