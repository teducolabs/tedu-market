namespace TeduMarket.Application.Revenue;

/// <summary>Cổng đọc Doanh thu phía Application; Infrastructure cài đặt bằng Dapper.</summary>
public interface IRevenueReader
{
    /// <summary>
    /// Doanh thu theo Instructor của Đơn <c>Paid</c> có Khoản chia ghi nhận trong [<paramref name="fromInclusive"/>, <paramref name="toExclusive"/>);
    /// <paramref name="instructorUserId"/> khác <c>null</c> thì chỉ trả Instructor có user đó.
    /// </summary>
    Task<IReadOnlyList<InstructorRevenueDto>> ListByInstructorAsync(
        DateTimeOffset? fromInclusive, DateTimeOffset? toExclusive, Guid? instructorUserId, CancellationToken cancellationToken);
}
