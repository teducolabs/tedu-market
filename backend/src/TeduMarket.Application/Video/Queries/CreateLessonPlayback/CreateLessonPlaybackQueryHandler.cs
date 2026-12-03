using Mediator;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Course;
using TeduMarket.Application.Enrollment;
using TeduMarket.Application.Identity;
using TeduMarket.Application.Instructor;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Course;
using TeduMarket.Domain.Identity;
using TeduMarket.Domain.Video;

namespace TeduMarket.Application.Video.Queries.CreateLessonPlayback;

public sealed class CreateLessonPlaybackQueryHandler(
    ICurrentUser currentUser,
    IInstructorProfileReader instructorProfileReader,
    ICourseRepository courseRepository,
    ILessonRepository lessonRepository,
    ILastApprovedVersionRepository lastApprovedVersionRepository,
    IEnrollmentReader enrollmentReader,
    IVideoReader videoReader,
    IPlaybackTokenService tokenService)
    : IQueryHandler<CreateLessonPlaybackQuery, PlaybackDto>
{
    public async ValueTask<PlaybackDto> Handle(CreateLessonPlaybackQuery query, CancellationToken cancellationToken)
    {
        var course = await courseRepository.FindAsync(query.CourseId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy Khóa học");
        await LessonAccess.FindLessonOfCourseAsync(lessonRepository, query.CourseId, query.LessonId, cancellationToken);
        await EnsureCanPlayAsync(course, query.LessonId, cancellationToken);

        var video = await videoReader.FindSourceByLessonAsync(query.LessonId, cancellationToken)
            ?? throw new NotFoundException("Bài học chưa có Video");
        if (video.VideoProcessingStatus != nameof(VideoProcessingStatus.Ready))
        {
            throw new DomainException("VIDEO_NOT_READY", "Video chưa sẵn sàng để phát");
        }

        var token = tokenService.Issue(VideoRules.EncodedDirectoryName(video.SourceFileName));
        return new PlaybackDto(PlaybackFileRules.PlaylistUrl(token.Value), token.ExpiresAt);
    }

    private async Task EnsureCanPlayAsync(Domain.Course.Course course, Guid lessonId, CancellationToken cancellationToken)
    {
        if (await IsAdminOrOwnerAsync(course, cancellationToken))
        {
            return;
        }

        // Học viên và Khách chỉ thấy Bản đã duyệt gần nhất: Bài học mới thêm sau khi duyệt chưa phát được (FR-16, FR-49).
        var version = await lastApprovedVersionRepository.FindByCourseAsync(course.CourseId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy Bài học");
        var lesson = version.ReadSnapshot().Lessons.FirstOrDefault(item => item.LessonId == lessonId)
            ?? throw new NotFoundException("Không tìm thấy Bài học");

        var hasEnrollment = currentUser.UserId is { } studentId
            && await enrollmentReader.ExistsAsync(studentId, course.CourseId, cancellationToken);
        var isPublicPreview = lesson.IsPreview && course.Status == CourseStatus.Published;
        if (!hasEnrollment && !isPublicPreview)
        {
            throw new ForbiddenException("Bạn cần mua khóa học để xem Bài học này");
        }
    }

    private async Task<bool> IsAdminOrOwnerAsync(Domain.Course.Course course, CancellationToken cancellationToken)
    {
        if (currentUser.IsInRole(RoleNames.Admin))
        {
            return true;
        }

        if (!currentUser.IsInRole(RoleNames.Instructor))
        {
            return false;
        }

        var ownProfileId = await CourseAccess.FindOwnProfileIdAsync(currentUser, instructorProfileReader, cancellationToken);
        return ownProfileId == course.InstructorProfileId;
    }
}
