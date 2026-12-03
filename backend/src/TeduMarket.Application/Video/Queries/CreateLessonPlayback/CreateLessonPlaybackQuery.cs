using Mediator;

namespace TeduMarket.Application.Video.Queries.CreateLessonPlayback;

/// <summary>
/// Xin Token phát cho Video của một Bài học (FR-16, FR-34, FR-46). Được phép: Admin, Instructor chủ khóa, Học viên có Enrollment
/// (theo Bản đã duyệt gần nhất), hoặc bất kỳ ai kể cả Khách nếu là Bài học xem thử của khóa Đã đăng.
/// </summary>
public sealed record CreateLessonPlaybackQuery(Guid CourseId, Guid LessonId) : IQuery<PlaybackDto>;
