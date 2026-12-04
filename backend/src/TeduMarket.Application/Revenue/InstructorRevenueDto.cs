namespace TeduMarket.Application.Revenue;

/// <summary>Doanh thu của một Instructor trong khoảng chọn kèm Khoản chia trong khoảng và Số dư hiện tại (FR-25).</summary>
public sealed record InstructorRevenueDto(
    Guid InstructorProfileId, string? InstructorDisplayName, decimal Revenue, int OrderCount, decimal ShareAmount, decimal Balance);
