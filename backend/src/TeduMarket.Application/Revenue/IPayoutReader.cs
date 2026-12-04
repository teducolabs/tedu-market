using TeduMarket.Application.Common.Paging;

namespace TeduMarket.Application.Revenue;

/// <summary>Cổng đọc Phiếu chi phía Application; Infrastructure cài đặt bằng Dapper.</summary>
public interface IPayoutReader
{
    /// <summary>Phiếu chi, mới nhất trước.</summary>
    Task<PagedResult<PayoutDto>> ListAsync(int pageNumber, int pageSize, CancellationToken cancellationToken);
}
