namespace TeduMarket.Application.Video;

/// <summary>Báo lỗi video kèm Bài học và Khóa học liên quan, cho Admin xem trong App quản trị (FR-50); mới nhất trước.</summary>
public sealed record VideoErrorReportDto(
    Guid VideoErrorReportId,
    Guid LessonId,
    string LessonTitle,
    Guid CourseId,
    string CourseTitle,
    Guid StudentId,
    string? StudentEmail,
    string VideoProcessingStatus,
    DateTimeOffset CreatedAt);
