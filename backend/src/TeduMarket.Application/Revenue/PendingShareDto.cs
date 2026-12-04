namespace TeduMarket.Application.Revenue;

/// <summary>Khoản chia chờ duyệt kèm Đơn, Khóa học và Instructor liên quan, cho Admin xem trong App quản trị (FR-47); cũ nhất trước.</summary>
public sealed record PendingShareDto(
    Guid RevenueShareId,
    string OrderCode,
    Guid CourseId,
    string CourseTitle,
    Guid InstructorProfileId,
    string? InstructorDisplayName,
    decimal Amount,
    int ShareRate,
    DateTimeOffset CreatedAt);
