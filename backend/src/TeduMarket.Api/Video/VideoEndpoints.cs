using Mediator;
using Microsoft.AspNetCore.Http.Features;
using TeduMarket.Api.Common;
using TeduMarket.Application.Video;
using TeduMarket.Application.Video.Commands.UploadVideo;
using TeduMarket.Application.Video.Queries.GetLessonVideo;

namespace TeduMarket.Api.Video;

/// <summary>Instructor và Admin tải lên Video mp4 (≤ 1 GB) cho Bài học và xem <c>VideoProcessingStatus</c> (T38, FR-35); quyền sở hữu kiểm tra trong Handler.</summary>
public static class VideoEndpoints
{
    /// <summary>Dư cho phần đầu request; thân request là chính file nên bằng đúng giới hạn file, phần vượt do Handler từ chối.</summary>
    private const long _requestBodyLimitBytes = VideoRules.MaxSizeBytes + (1024 * 1024);

    public static IEndpointRouteBuilder MapVideoEndpoints(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/courses/{courseId:guid}/lessons/{lessonId:guid}/video").WithTags("Videos");

        group.MapPut("/", async (Guid courseId, Guid lessonId, string? fileName, HttpContext httpContext, IMediator mediator, CancellationToken cancellationToken) =>
            {
                // Kestrel mặc định chỉ nhận 30 MB; nâng riêng cho endpoint này trước khi đọc thân request.
                var limit = httpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
                if (limit is { IsReadOnly: false })
                {
                    limit.MaxRequestBodySize = _requestBodyLimitBytes;
                }

                var video = await mediator.Send(
                    new UploadVideoCommand(courseId, lessonId, fileName, httpContext.Request.ContentLength, httpContext.Request.Body),
                    cancellationToken);
                return Results.Ok(video);
            })
            .Produces<VideoDto>()
            .RequireAuthorization(AuthorizationPolicies.InstructorOrAdmin);

        group.MapGet("/", async (Guid courseId, Guid lessonId, IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetLessonVideoQuery(courseId, lessonId), cancellationToken)))
            .Produces<VideoDto>()
            .RequireAuthorization(AuthorizationPolicies.InstructorOrAdmin);

        return api;
    }
}
