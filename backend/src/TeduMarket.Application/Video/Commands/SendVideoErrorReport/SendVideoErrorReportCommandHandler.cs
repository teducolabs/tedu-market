using Mediator;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Course;
using TeduMarket.Application.Enrollment;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Course;
using TeduMarket.Domain.Identity;
using TeduMarket.Domain.Video;

namespace TeduMarket.Application.Video.Commands.SendVideoErrorReport;

public sealed class SendVideoErrorReportCommandHandler(
    ICurrentUser currentUser,
    ILessonRepository lessonRepository,
    IEnrollmentReader enrollmentReader,
    IVideoReader videoReader,
    IVideoErrorReportRepository reportRepository,
    IVideoErrorReportReader reportReader,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : ICommandHandler<SendVideoErrorReportCommand, VideoErrorReportDto>
{
    public async ValueTask<VideoErrorReportDto> Handle(SendVideoErrorReportCommand command, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(RoleNames.Student) || currentUser.UserId is not { } studentId)
        {
            throw new ForbiddenException("Chỉ Học viên mới được gửi Báo lỗi video");
        }

        await LessonAccess.FindLessonOfCourseAsync(lessonRepository, command.CourseId, command.LessonId, cancellationToken);
        if (!await enrollmentReader.ExistsAsync(studentId, command.CourseId, cancellationToken))
        {
            throw new ForbiddenException("Bạn cần mua khóa học để gửi Báo lỗi video");
        }

        var video = await videoReader.FindSourceByLessonAsync(command.LessonId, cancellationToken)
            ?? throw new NotFoundException("Bài học chưa có Video");
        if (video.VideoProcessingStatus != nameof(VideoProcessingStatus.Failed))
        {
            throw new DomainException("VIDEO_NOT_FAILED", "Video của Bài học này không gặp lỗi xử lý");
        }

        if (!await reportReader.ExistsAsync(studentId, command.LessonId, cancellationToken))
        {
            reportRepository.Add(VideoErrorReport.Create(studentId, command.LessonId, timeProvider.GetUtcNow()));
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return await reportReader.FindAsync(studentId, command.LessonId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy Báo lỗi video");
    }
}
