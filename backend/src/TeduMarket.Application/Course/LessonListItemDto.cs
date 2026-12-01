namespace TeduMarket.Application.Course;

/// <param name="LessonId">Id Bài học.</param>
/// <param name="CourseId">Id Khóa học chứa bài.</param>
/// <param name="LessonTitle">Tiêu đề bài học.</param>
/// <param name="LessonOrder">Thứ tự trong khóa, từ 1.</param>
/// <param name="IsPreview">Có phải Bài học xem thử hay không.</param>
/// <param name="VideoProcessingStatus">Trạng thái xử lý Video của bài: <c>Processing</c>, <c>Ready</c> hoặc <c>Failed</c>; <c>null</c> nếu bài chưa có Video.</param>
public sealed record LessonListItemDto(
    Guid LessonId,
    Guid CourseId,
    string LessonTitle,
    int LessonOrder,
    bool IsPreview,
    string? VideoProcessingStatus);
