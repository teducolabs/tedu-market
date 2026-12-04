namespace TeduMarket.Application.Revenue;

/// <summary>Kết quả thử Duyệt Khoản chia.</summary>
public enum RevenueShareApprovalOutcome
{
    Approved,
    NotFound,
    AlreadyApproved,
}

/// <summary>Thông tin Khoản chia vừa duyệt; chỉ có khi <see cref="Outcome"/> là <see cref="RevenueShareApprovalOutcome.Approved"/>.</summary>
public sealed record RevenueShareApprovalResult(RevenueShareApprovalOutcome Outcome, Guid InstructorProfileId = default, decimal Amount = 0);

/// <summary>Duyệt Khoản chia bằng UPDATE có điều kiện (<c>status = PendingShare</c>) nên hai Admin duyệt cùng lúc chỉ một bên thắng (FR-47, NFR-04).</summary>
public interface IRevenueShareApprover
{
    Task<RevenueShareApprovalResult> TryApproveAsync(Guid revenueShareId, Guid adminId, DateTimeOffset now, CancellationToken cancellationToken);
}
