namespace TeduMarket.Application.Enrollment;

/// <summary>Một dòng của Khóa học của tôi; nội dung lấy từ Bản đã duyệt gần nhất nên khóa đang chờ duyệt lại hay bị từ chối vẫn hiện.</summary>
public sealed record MyCourseDto(
    Guid CourseId,
    string Title,
    string Slug,
    string? ThumbnailUrl,
    string? InstructorDisplayName,
    DateTimeOffset EnrolledAt);
