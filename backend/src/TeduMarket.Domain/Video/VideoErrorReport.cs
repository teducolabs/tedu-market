namespace TeduMarket.Domain.Video;

/// <summary>Báo lỗi video của một Học viên gửi Admin cho một Bài học có Video lỗi xử lý; mỗi cặp (Học viên, Bài học) chỉ có một (FR-50).</summary>
public sealed class VideoErrorReport
{
    private VideoErrorReport()
    {
    }

    public Guid VideoErrorReportId { get; private set; }

    /// <summary>Id người dùng của Học viên gửi; không đổi sau khi tạo.</summary>
    public Guid StudentId { get; private set; }

    /// <summary>Id Bài học có Video lỗi; không đổi sau khi tạo.</summary>
    public Guid LessonId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static VideoErrorReport Create(Guid studentId, Guid lessonId, DateTimeOffset createdAt)
    {
        if (studentId == Guid.Empty)
        {
            throw new Common.DomainException("INVALID_VIDEO_ERROR_REPORT", "Báo lỗi video phải thuộc một Học viên");
        }

        if (lessonId == Guid.Empty)
        {
            throw new Common.DomainException("INVALID_VIDEO_ERROR_REPORT", "Báo lỗi video phải thuộc một Bài học");
        }

        return new VideoErrorReport
        {
            VideoErrorReportId = Guid.CreateVersion7(),
            StudentId = studentId,
            LessonId = lessonId,
            CreatedAt = createdAt,
        };
    }
}
