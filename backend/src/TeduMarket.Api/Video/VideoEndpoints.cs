using Mediator;
using Microsoft.AspNetCore.Http.Features;
using TeduMarket.Api.Common;
using TeduMarket.Application.Common.Paging;
using TeduMarket.Application.Video;
using TeduMarket.Application.Video.Commands.SendVideoErrorReport;
using TeduMarket.Application.Video.Commands.UploadVideo;
using TeduMarket.Application.Video.Queries.CreateLessonPlayback;
using TeduMarket.Application.Video.Queries.GetLearningCourse;
using TeduMarket.Application.Video.Queries.GetLessonVideo;
using TeduMarket.Application.Video.Queries.GetPlaybackFile;
using TeduMarket.Application.Video.Queries.ListVideoErrorReports;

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

        // Khách xem Bài học xem thử nên endpoint cho phép ẩn danh; quyền thật kiểm tra trong Handler (NFR-08, NFR-21).
        api.MapPost("/courses/{courseId:guid}/lessons/{lessonId:guid}/playback-token", async (Guid courseId, Guid lessonId, IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new CreateLessonPlaybackQuery(courseId, lessonId), cancellationToken)))
            .Produces<PlaybackDto>()
            .WithTags("Videos")
            .AllowAnonymous();

        // Trang học: Học viên có Enrollment, Khách và Học viên xem Bài học xem thử; quyền kiểm trong Handler (T58, FR-16, FR-46).
        api.MapGet("/courses/{courseId:guid}/learning", async (Guid courseId, IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetLearningCourseQuery(courseId), cancellationToken)))
            .Produces<LearningCourseDto>()
            .WithTags("Videos")
            .AllowAnonymous();

        // Playlist, segment và khóa đều đi qua đây; chỉ kiểm tra chữ ký Token phát rồi giao file cho Nginx (hoặc tự stream khi dev).
        api.MapGet("/video-playback/{token}/{fileName}", async Task<IResult> (string token, string fileName, HttpContext httpContext, IMediator mediator, CancellationToken cancellationToken) =>
            {
                var file = await mediator.Send(new GetPlaybackFileQuery(token, fileName), cancellationToken);
                httpContext.Response.Headers.CacheControl = file.IsKey ? "no-store" : "private, max-age=3600";
                if (file.AccelRedirectPath is null)
                {
                    return Results.File(file.PhysicalPath, file.ContentType, enableRangeProcessing: true);
                }

                httpContext.Response.ContentType = file.ContentType;
                httpContext.Response.Headers["X-Accel-Redirect"] = file.AccelRedirectPath;
                return Results.Empty;
            })
            .Produces(StatusCodes.Status200OK)
            .WithTags("Videos")
            .AllowAnonymous();

        // Học viên có Enrollment gửi Báo lỗi video cho Bài học có Video lỗi (T57, FR-50); Admin xem danh sách.
        api.MapPost("/courses/{courseId:guid}/lessons/{lessonId:guid}/video-error-reports", async (Guid courseId, Guid lessonId, IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new SendVideoErrorReportCommand(courseId, lessonId), cancellationToken)))
            .Produces<VideoErrorReportDto>()
            .WithTags("Videos")
            .RequireAuthorization(AuthorizationPolicies.Student);

        api.MapGet("/video-error-reports", async (int? pageNumber, int? pageSize, IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new ListVideoErrorReportsQuery(pageNumber ?? 1, pageSize ?? ListVideoErrorReportsQuery.DefaultPageSize), cancellationToken)))
            .Produces<PagedResult<VideoErrorReportDto>>()
            .WithTags("Videos")
            .RequireAuthorization(AuthorizationPolicies.Admin);

        return api;
    }
}
