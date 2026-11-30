using Mediator;

namespace TeduMarket.Application.Course.Commands.RejectCourse;

/// <summary>Admin từ chối khóa đang Chờ duyệt (khóa học) kèm Lý do từ chối bắt buộc (FR-49).</summary>
public sealed record RejectCourseCommand(Guid CourseId, string? RejectionReason) : ICommand<CourseDto>;
