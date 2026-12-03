using Mediator;

namespace TeduMarket.Application.Video.Commands.SendVideoErrorReport;

/// <summary>Học viên có Enrollment gửi Báo lỗi video cho Bài học có Video lỗi xử lý (FR-50); gửi lại trả bản đã có.</summary>
public sealed record SendVideoErrorReportCommand(Guid CourseId, Guid LessonId) : ICommand<VideoErrorReportDto>;
