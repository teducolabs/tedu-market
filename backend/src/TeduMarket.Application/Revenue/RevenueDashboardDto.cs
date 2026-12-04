namespace TeduMarket.Application.Revenue;

/// <summary>Dashboard Doanh thu: bảng theo Instructor và tổng Doanh thu của các dòng trả về (FR-25).</summary>
public sealed record RevenueDashboardDto(IReadOnlyList<InstructorRevenueDto> Items, decimal TotalRevenue);
