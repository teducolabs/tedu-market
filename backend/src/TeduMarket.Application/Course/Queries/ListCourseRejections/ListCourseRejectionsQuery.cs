using Mediator;

namespace TeduMarket.Application.Course.Queries.ListCourseRejections;

/// <summary>Admin hoặc Instructor sở hữu khóa xem các Lần từ chối, mới nhất trước (FR-49).</summary>
public sealed record ListCourseRejectionsQuery(Guid CourseId) : IQuery<IReadOnlyList<CourseRejectionDto>>;
