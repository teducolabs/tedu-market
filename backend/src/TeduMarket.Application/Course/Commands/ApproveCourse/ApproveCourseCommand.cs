using Mediator;

namespace TeduMarket.Application.Course.Commands.ApproveCourse;

/// <summary>Admin duyệt khóa đang Chờ duyệt (khóa học) để đăng (FR-36).</summary>
public sealed record ApproveCourseCommand(Guid CourseId) : ICommand<CourseDto>;
