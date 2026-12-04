using TeduMarket.Application.Common.Paging;
using TeduMarket.Application.Identity;
using TeduMarket.Application.Revenue;

namespace TeduMarket.Application.Tests.Revenue;

internal sealed class FakeRevenueShareApprover(RevenueShareApprovalResult result) : IRevenueShareApprover
{
    public int Calls { get; private set; }

    public Guid? LastAdminId { get; private set; }

    public DateTimeOffset? LastNow { get; private set; }

    public Task<RevenueShareApprovalResult> TryApproveAsync(Guid revenueShareId, Guid adminId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        Calls++;
        LastAdminId = adminId;
        LastNow = now;
        return Task.FromResult(result);
    }
}

internal sealed class FakeRevenueShareReader(decimal balance = 0) : IRevenueShareReader
{
    public List<PendingShareDto> Pending { get; } = [];

    public int ListCalls { get; private set; }

    public int BalanceCalls { get; private set; }

    public Guid? LastBalanceInstructorProfileId { get; private set; }

    public Task<PagedResult<PendingShareDto>> ListPendingAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        ListCalls++;
        return Task.FromResult(new PagedResult<PendingShareDto>([.. Pending], pageNumber, pageSize, Pending.Count));
    }

    public List<InstructorBalanceDto> Balances { get; } = [];

    public int ListBalancesCalls { get; private set; }

    public Task<IReadOnlyList<InstructorBalanceDto>> ListInstructorBalancesAsync(CancellationToken cancellationToken)
    {
        ListBalancesCalls++;
        return Task.FromResult<IReadOnlyList<InstructorBalanceDto>>([.. Balances]);
    }

    public Task<decimal> GetBalanceAsync(Guid instructorProfileId, CancellationToken cancellationToken)
    {
        BalanceCalls++;
        LastBalanceInstructorProfileId = instructorProfileId;
        return Task.FromResult(balance);
    }
}

internal sealed class ShareUser(string? role) : ICurrentUser
{
    public Guid? UserId { get; } = Guid.NewGuid();

    public bool IsInRole(string roleName) => role is not null && roleName == role;
}

internal sealed class FakePayoutCreator(PayoutCreationOutcome outcome) : IPayoutCreator
{
    public int Calls { get; private set; }

    public TeduMarket.Domain.Revenue.Payout? LastPayout { get; private set; }

    public Task<PayoutCreationOutcome> TryCreateAsync(TeduMarket.Domain.Revenue.Payout payout, CancellationToken cancellationToken)
    {
        Calls++;
        LastPayout = payout;
        return Task.FromResult(outcome);
    }
}

internal sealed class FakePayoutReader : IPayoutReader
{
    public List<PayoutDto> Payouts { get; } = [];

    public int ListCalls { get; private set; }

    public Task<PagedResult<PayoutDto>> ListAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        ListCalls++;
        return Task.FromResult(new PagedResult<PayoutDto>([.. Payouts], pageNumber, pageSize, Payouts.Count));
    }
}

internal sealed class FakeRevenueReader : IRevenueReader
{
    public List<InstructorRevenueDto> Items { get; } = [];

    public int Calls { get; private set; }

    public DateTimeOffset? LastFrom { get; private set; }

    public DateTimeOffset? LastTo { get; private set; }

    public Guid? LastInstructorUserId { get; private set; }

    public Task<IReadOnlyList<InstructorRevenueDto>> ListByInstructorAsync(
        DateTimeOffset? fromInclusive, DateTimeOffset? toExclusive, Guid? instructorUserId, CancellationToken cancellationToken)
    {
        Calls++;
        LastFrom = fromInclusive;
        LastTo = toExclusive;
        LastInstructorUserId = instructorUserId;
        return Task.FromResult<IReadOnlyList<InstructorRevenueDto>>([.. Items]);
    }
}
