namespace TeduMarket.Application.Revenue;

/// <summary>Phiếu chi kèm Tên hiển thị của Instructor, cho Admin xem trong App quản trị (FR-48); mới nhất trước.</summary>
public sealed record PayoutDto(
    Guid PayoutId, Guid InstructorProfileId, string? InstructorDisplayName, decimal Amount, Guid CreatedByUserId, DateTimeOffset CreatedAt);
