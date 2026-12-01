using Mediator;

namespace TeduMarket.Application.Enrollment.Queries.ListMyCourses;

/// <summary>Học viên xem Khóa học của tôi (<c>/my-courses</c>): các khóa có Enrollment của chính mình.</summary>
public sealed record ListMyCoursesQuery : IQuery<IReadOnlyList<MyCourseDto>>;
