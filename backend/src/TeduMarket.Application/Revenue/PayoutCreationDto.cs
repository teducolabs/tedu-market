namespace TeduMarket.Application.Revenue;

/// <summary>Kết quả Tạo phiếu chi: Phiếu chi vừa tạo và Số dư mới của Instructor sau khi trừ Phiếu chi (FR-48).</summary>
public sealed record PayoutCreationDto(
    Guid PayoutId, Guid InstructorProfileId, decimal Amount, decimal Balance, Guid CreatedByUserId, DateTimeOffset CreatedAt);
