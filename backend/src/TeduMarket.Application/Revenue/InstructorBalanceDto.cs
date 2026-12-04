namespace TeduMarket.Application.Revenue;

/// <summary>Instructor kèm Số dư hiện tại, cho Admin chọn khi Tạo phiếu chi (FR-48).</summary>
public sealed record InstructorBalanceDto(Guid InstructorProfileId, string? InstructorDisplayName, decimal Balance);
