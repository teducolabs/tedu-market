using Mediator;

namespace TeduMarket.Application.Course.Commands.SubmitCourse;

/// <summary>Gửi duyệt khóa Chưa đăng (FR-21): Instructor → Chờ duyệt, Admin tự đăng nên → Đã đăng.</summary>
public sealed record SubmitCourseCommand(Guid CourseId) : ICommand<CourseDto>;
