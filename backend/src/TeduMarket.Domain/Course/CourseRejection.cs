namespace TeduMarket.Domain.Course;

/// <summary>Lần từ chối: bản ghi một lần Admin từ chối Khóa học kèm Lý do từ chối; không bao giờ xóa sau khi Gửi lại (FR-49).</summary>
public sealed class CourseRejection
{
    private CourseRejection()
    {
    }

    public Guid CourseRejectionId { get; private set; }

    public Guid CourseId { get; private set; }

    public string RejectionReason { get; private set; } = string.Empty;

    /// <summary>Id người dùng Admin đã từ chối.</summary>
    public Guid RejectedByUserId { get; private set; }

    public DateTimeOffset RejectedAt { get; private set; }

    public static CourseRejection Create(Guid courseId, string? rejectionReason, Guid rejectedByUserId, DateTimeOffset rejectedAt)
    {
        var trimmed = rejectionReason?.Trim();
        if (courseId == Guid.Empty || rejectedByUserId == Guid.Empty
            || string.IsNullOrEmpty(trimmed) || trimmed.Length > Course.RejectionReasonMaxLength)
        {
            throw new Common.DomainException("INVALID_COURSE_REJECTION", "Lần từ chối cần Khóa học, người từ chối và Lý do từ chối hợp lệ");
        }

        return new CourseRejection
        {
            CourseRejectionId = Guid.CreateVersion7(),
            CourseId = courseId,
            RejectionReason = trimmed,
            RejectedByUserId = rejectedByUserId,
            RejectedAt = rejectedAt,
        };
    }
}
