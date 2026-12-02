using Mediator;
using TeduMarket.Application.Course;
using TeduMarket.Application.Identity;
using TeduMarket.Application.Instructor;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Course;
using TeduMarket.Domain.Video;
using VideoAggregate = TeduMarket.Domain.Video.Video;

namespace TeduMarket.Application.Video.Commands.UploadVideo;

public sealed class UploadVideoCommandHandler(
    ICurrentUser currentUser,
    IInstructorProfileReader instructorProfileReader,
    ICourseRepository courseRepository,
    ILessonRepository lessonRepository,
    IVideoRepository videoRepository,
    IVideoStorage videoStorage,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : ICommandHandler<UploadVideoCommand, VideoDto>
{
    private const int _copyBufferSize = 81920;

    public async ValueTask<VideoDto> Handle(UploadVideoCommand command, CancellationToken cancellationToken)
    {
        await LessonAccess.FindCourseForModifyAsync(currentUser, instructorProfileReader, courseRepository, command.CourseId, cancellationToken);
        await LessonAccess.FindLessonOfCourseAsync(lessonRepository, command.CourseId, command.LessonId, cancellationToken);

        var header = new byte[VideoRules.HeaderLength];
        var headerRead = await command.Content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
        if (!VideoRules.HasMp4Signature(header.AsSpan(0, headerRead)))
        {
            throw new DomainException("INVALID_VIDEO_FILE", "File không phải mp4");
        }

        var existing = await videoRepository.FindByLessonAsync(command.LessonId, cancellationToken);
        var previousFileName = existing?.SourceFileName;
        var sourceFileName = VideoRules.NewSourceFileName();
        VideoAggregate video;
        try
        {
            var sizeBytes = await WriteSourceAsync(sourceFileName, header.AsMemory(0, headerRead), command.Content, cancellationToken);
            var now = timeProvider.GetUtcNow();
            if (existing is null)
            {
                video = VideoAggregate.Create(command.LessonId, sourceFileName, sizeBytes, now);
                videoRepository.Add(video);
            }
            else
            {
                existing.Replace(sourceFileName, sizeBytes, now);
                video = existing;
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await videoStorage.DeleteSourceAsync(sourceFileName, CancellationToken.None);
            throw;
        }

        if (previousFileName is not null)
        {
            await videoStorage.DeleteSourceAsync(previousFileName, cancellationToken);
            await videoStorage.DeleteEncodedAsync(previousFileName, cancellationToken);
        }

        return new VideoDto(video.VideoId, video.LessonId, video.VideoProcessingStatus.ToString(), video.SizeBytes);
    }

    private async Task<long> WriteSourceAsync(string sourceFileName, ReadOnlyMemory<byte> header, Stream content, CancellationToken cancellationToken)
    {
        await using var target = videoStorage.OpenSourceWrite(sourceFileName);
        await target.WriteAsync(header, cancellationToken);
        long total = header.Length;
        var buffer = new byte[_copyBufferSize];
        int read;
        while ((read = await content.ReadAsync(buffer, cancellationToken)) > 0)
        {
            total += read;
            if (total > VideoRules.MaxSizeBytes)
            {
                throw new DomainException("VIDEO_TOO_LARGE", "Video tối đa 1 GB");
            }

            await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }

        return total;
    }
}
