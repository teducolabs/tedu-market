using Microsoft.EntityFrameworkCore;
using TeduMarket.Application.Revenue;
using TeduMarket.Domain.Revenue;
using TeduMarket.Infrastructure.Persistence;

namespace TeduMarket.Infrastructure.Revenue;

internal sealed class RevenueShareApprover(AppDbContext dbContext) : IRevenueShareApprover
{
    public async Task<RevenueShareApprovalResult> TryApproveAsync(
        Guid revenueShareId, Guid adminId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var shares = dbContext.Set<RevenueShare>();
        var changed = await shares
            .Where(share => share.RevenueShareId == revenueShareId && share.Status == RevenueShareStatus.PendingShare)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(share => share.Status, RevenueShareStatus.ApprovedShare)
                    .SetProperty(share => share.ApprovedAt, now)
                    .SetProperty(share => share.ApprovedByUserId, adminId),
                cancellationToken);

        var share = await shares.AsNoTracking()
            .Where(candidate => candidate.RevenueShareId == revenueShareId)
            .Select(candidate => new { candidate.InstructorProfileId, candidate.Amount })
            .SingleOrDefaultAsync(cancellationToken);
        if (share is null)
        {
            return new RevenueShareApprovalResult(RevenueShareApprovalOutcome.NotFound);
        }

        return changed == 0
            ? new RevenueShareApprovalResult(RevenueShareApprovalOutcome.AlreadyApproved)
            : new RevenueShareApprovalResult(RevenueShareApprovalOutcome.Approved, share.InstructorProfileId, share.Amount);
    }
}
