using Mediator;

namespace TeduMarket.Application.Video.Queries.GetLearningCourse;

/// <summary>
/// Khóa học và danh sách Bài học kèm trạng thái Video cho Trang học (FR-16, FR-35, FR-46). Học viên có Enrollment xem được mọi lúc
/// (kể cả khóa bị ẩn); người khác chỉ xem được khóa Đã đăng.
/// </summary>
public sealed record GetLearningCourseQuery(Guid CourseId) : IQuery<LearningCourseDto>;
