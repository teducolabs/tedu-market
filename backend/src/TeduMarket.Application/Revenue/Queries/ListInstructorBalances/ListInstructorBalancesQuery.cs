using Mediator;

namespace TeduMarket.Application.Revenue.Queries.ListInstructorBalances;

/// <summary>Admin xem Số dư của mọi Instructor để chọn khi Tạo phiếu chi (FR-48).</summary>
public sealed record ListInstructorBalancesQuery : IQuery<IReadOnlyList<InstructorBalanceDto>>;
