using Mediator;

namespace TeduMarket.Application.Course.Commands.ResubmitCourse;

/// <summary>Gửi lại khóa Bị từ chối, đưa khóa về Chờ duyệt (khóa học) (FR-51).</summary>
public sealed record ResubmitCourseCommand(Guid CourseId) : ICommand<CourseDto>;
