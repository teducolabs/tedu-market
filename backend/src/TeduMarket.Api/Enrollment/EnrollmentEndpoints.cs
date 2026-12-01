using Mediator;
using TeduMarket.Api.Common;
using TeduMarket.Application.Enrollment;
using TeduMarket.Application.Enrollment.Queries.ListMyCourses;

namespace TeduMarket.Api.Enrollment;

/// <summary>Học viên xem Khóa học của tôi (T41, FR-15); chỉ trả khóa của chính người gọi nên không có tham số định danh Học viên.</summary>
public static class EnrollmentEndpoints
{
    public static IEndpointRouteBuilder MapEnrollmentEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapGet("/my-courses", async (IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new ListMyCoursesQuery(), cancellationToken)))
            .WithTags("Enrollments")
            .Produces<IReadOnlyList<MyCourseDto>>()
            .RequireAuthorization(AuthorizationPolicies.Student);

        return api;
    }
}
