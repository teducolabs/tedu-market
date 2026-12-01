namespace TeduMarket.Domain.Video;

/// <summary>Video của một Bài học: file mp4 gốc đã nhận và <see cref="VideoProcessingStatus"/> (FR-35); mỗi Bài học tối đa một Video.</summary>
public sealed class Video
{
    /// <summary>Dung lượng tối đa của file mp4: 1 GB.</summary>
    public const long MaxSizeBytes = 1024L * 1024 * 1024;

    private Video()
    {
    }

    public Guid VideoId { get; private set; }

    /// <summary>Id Bài học sở hữu Video; không đổi sau khi tạo.</summary>
    public Guid LessonId { get; private set; }

    /// <summary>Tên file gốc trong kho lưu trữ: GUID cộng <c>.mp4</c>, không lấy từ tên người dùng gửi.</summary>
    public string SourceFileName { get; private set; } = string.Empty;

    public long SizeBytes { get; private set; }

    public VideoProcessingStatus VideoProcessingStatus { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? UpdatedAt { get; private set; }

    /// <summary>Tạo Video ở trạng thái đang xử lý.</summary>
    public static Video Create(Guid lessonId, string? sourceFileName, long sizeBytes, DateTimeOffset createdAt)
    {
        if (lessonId == Guid.Empty)
        {
            throw new Common.DomainException("INVALID_VIDEO", "Video phải thuộc một Bài học");
        }

        EnsureValidFile(sourceFileName, sizeBytes);
        return new Video
        {
            VideoId = Guid.CreateVersion7(),
            LessonId = lessonId,
            SourceFileName = sourceFileName!,
            SizeBytes = sizeBytes,
            VideoProcessingStatus = VideoProcessingStatus.Processing,
            CreatedAt = createdAt,
        };
    }

    /// <summary>Thay file gốc khi tải lên lại: giữ <see cref="VideoId"/> và quay về đang xử lý.</summary>
    public void Replace(string? sourceFileName, long sizeBytes, DateTimeOffset updatedAt)
    {
        EnsureValidFile(sourceFileName, sizeBytes);
        SourceFileName = sourceFileName!;
        SizeBytes = sizeBytes;
        VideoProcessingStatus = VideoProcessingStatus.Processing;
        UpdatedAt = updatedAt;
    }

    private static void EnsureValidFile(string? sourceFileName, long sizeBytes)
    {
        if (string.IsNullOrWhiteSpace(sourceFileName))
        {
            throw new Common.DomainException("INVALID_VIDEO", "Thiếu tên file Video");
        }

        if (sizeBytes < 1 || sizeBytes > MaxSizeBytes)
        {
            throw new Common.DomainException("INVALID_VIDEO", "Dung lượng Video phải từ 1 byte tới 1 GB");
        }
    }
}
