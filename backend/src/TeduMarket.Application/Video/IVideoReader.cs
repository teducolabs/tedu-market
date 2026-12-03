namespace TeduMarket.Application.Video;

/// <summary>Cổng đọc phía Application; Infrastructure cài đặt bằng Dapper.</summary>
public interface IVideoReader
{
    Task<VideoDto?> FindByLessonAsync(Guid lessonId, CancellationToken cancellationToken);

    /// <summary>Trạng thái xử lý và tên file gốc của Video của Bài học, để cấp Token phát; <c>null</c> nếu Bài học chưa có Video.</summary>
    Task<VideoSourceDto?> FindSourceByLessonAsync(Guid lessonId, CancellationToken cancellationToken);
}
