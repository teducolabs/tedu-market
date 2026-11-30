using Mediator;

namespace TeduMarket.Application.Course.Queries.GetCourse;

/// <summary>Admin hoặc Instructor sở hữu khóa đọc lại thông tin khóa (mọi trạng thái) để nạp form sửa (FR-19, FR-22).</summary>
public sealed record GetCourseQuery(Guid CourseId) : IQuery<CourseDto>;
