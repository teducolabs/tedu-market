using TeduMarket.Application.Common.Paging;

namespace TeduMarket.Application.Video;

/// <summary>Cổng đọc Báo lỗi video phía Application; Infrastructure cài đặt bằng Dapper.</summary>
public interface IVideoErrorReportReader
{
    /// <summary>Học viên đã gửi Báo lỗi video cho Bài học chưa (gửi lại không tạo bản ghi mới).</summary>
    Task<bool> ExistsAsync(Guid studentId, Guid lessonId, CancellationToken cancellationToken);

    Task<VideoErrorReportDto?> FindAsync(Guid studentId, Guid lessonId, CancellationToken cancellationToken);

    Task<PagedResult<VideoErrorReportDto>> ListAsync(int pageNumber, int pageSize, CancellationToken cancellationToken);
}
