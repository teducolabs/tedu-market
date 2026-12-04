using Microsoft.EntityFrameworkCore;
using TeduMarket.Application.Revenue;
using TeduMarket.Domain.Instructor;
using TeduMarket.Domain.Revenue;
using TeduMarket.Infrastructure.Persistence;

namespace TeduMarket.Infrastructure.Revenue;

internal sealed class PayoutCreator(AppDbContext dbContext) : IPayoutCreator
{
    public async Task<PayoutCreationOutcome> TryCreateAsync(Payout payout, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        // Khóa dòng Hồ sơ Instructor: Phiếu chi song song của cùng Instructor xếp hàng, mỗi lần đọc Số dư thấy Phiếu chi trước đã ghi.
        var locked = await dbContext.Set<InstructorProfile>()
            .FromSql($"SELECT * FROM instructor_profiles WHERE instructor_profile_id = {payout.InstructorProfileId} FOR UPDATE")
            .AsNoTracking()
            .AnyAsync(cancellationToken);
        if (!locked)
        {
            return PayoutCreationOutcome.InstructorNotFound;
        }

        var approved = await dbContext.Set<RevenueShare>()
            .Where(share => share.InstructorProfileId == payout.InstructorProfileId && share.Status == RevenueShareStatus.ApprovedShare)
            .SumAsync(share => share.Amount, cancellationToken);
        var paidOut = await dbContext.Set<Payout>()
            .Where(existing => existing.InstructorProfileId == payout.InstructorProfileId)
            .SumAsync(existing => existing.Amount, cancellationToken);
        if (payout.Amount > approved - paidOut)
        {
            return PayoutCreationOutcome.ExceedsBalance;
        }

        dbContext.Set<Payout>().Add(payout);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return PayoutCreationOutcome.Created;
    }
}
