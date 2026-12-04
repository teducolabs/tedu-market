using TeduMarket.Application.Common.Paging;

namespace TeduMarket.Application.Revenue;

/// <summary>Cổng đọc Khoản chia và Số dư phía Application; Infrastructure cài đặt bằng Dapper.</summary>
public interface IRevenueShareReader
{
    /// <summary>Khoản chia chờ duyệt, cũ nhất trước.</summary>
    Task<PagedResult<PendingShareDto>> ListPendingAsync(int pageNumber, int pageSize, CancellationToken cancellationToken);

    /// <summary>Số dư của Instructor: tổng Khoản chia đã duyệt trừ tổng Phiếu chi.</summary>
    Task<decimal> GetBalanceAsync(Guid instructorProfileId, CancellationToken cancellationToken);

    /// <summary>Mọi Instructor kèm Số dư, sắp theo Tên hiển thị (Instructor chưa có tên xếp sau).</summary>
    Task<IReadOnlyList<InstructorBalanceDto>> ListInstructorBalancesAsync(CancellationToken cancellationToken);
}
