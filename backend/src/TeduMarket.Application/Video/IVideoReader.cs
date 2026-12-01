namespace TeduMarket.Application.Video;

/// <summary>Cổng đọc phía Application; Infrastructure cài đặt bằng Dapper.</summary>
public interface IVideoReader
{
    Task<VideoDto?> FindByLessonAsync(Guid lessonId, CancellationToken cancellationToken);
}
