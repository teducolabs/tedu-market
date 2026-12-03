namespace TeduMarket.Application.Video;

/// <summary>Bài học trong Trang học.</summary>
/// <param name="LessonId">Id Bài học.</param>
/// <param name="LessonTitle">Tiêu đề bài học.</param>
/// <param name="LessonOrder">Thứ tự trong khóa, từ 1.</param>
/// <param name="IsPreview">Có phải Bài học xem thử hay không.</param>
/// <param name="VideoProcessingStatus">Trạng thái xử lý Video: <c>Processing</c>, <c>Ready</c> hoặc <c>Failed</c>; <c>null</c> nếu bài chưa có Video.</param>
/// <param name="HasReportedVideoError">Người gọi đã gửi Báo lỗi video cho Bài học này; luôn <c>false</c> với Khách và Học viên chưa có Enrollment.</param>
public sealed record LearningLessonDto(Guid LessonId, string LessonTitle, int LessonOrder, bool IsPreview, string? VideoProcessingStatus, bool HasReportedVideoError);

/// <summary>Khóa học trong Trang học, lấy từ Bản đã duyệt gần nhất nên khóa chờ duyệt lại hay bị từ chối vẫn học được với Học viên có Enrollment.</summary>
/// <param name="CourseId">Id Khóa học.</param>
/// <param name="Title">Tiêu đề khóa học.</param>
/// <param name="Slug">Slug khóa học, dùng quay về Chi tiết khóa học.</param>
/// <param name="HasEnrollment">Người gọi có Enrollment của khóa; <c>false</c> thì chỉ phát được Bài học xem thử.</param>
/// <param name="Lessons">Các Bài học theo thứ tự.</param>
public sealed record LearningCourseDto(Guid CourseId, string Title, string Slug, bool HasEnrollment, IReadOnlyList<LearningLessonDto> Lessons);
