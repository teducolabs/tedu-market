namespace TeduMarket.Domain.Video;

public interface IVideoRepository
{
    void Add(Video video);

    /// <summary>Video của Bài học (đang được theo dõi để thay thế), <c>null</c> khi chưa có.</summary>
    Task<Video?> FindByLessonAsync(Guid lessonId, CancellationToken cancellationToken);
}
