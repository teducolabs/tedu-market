using Mediator;

namespace TeduMarket.Application.Course.Queries.GetPublishedCourse;

/// <summary>Khách hoặc Học viên mở <c>/courses/[slug]</c>: Chi tiết khóa học của khóa Đã đăng (FR-02).</summary>
public sealed record GetPublishedCourseQuery(string Slug) : IQuery<PublishedCourseDetailDto>;
