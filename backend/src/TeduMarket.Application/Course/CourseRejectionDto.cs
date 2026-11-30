namespace TeduMarket.Application.Course;

/// <param name="CourseRejectionId">Id Lần từ chối.</param>
/// <param name="CourseId">Id Khóa học bị từ chối.</param>
/// <param name="RejectionReason">Lý do từ chối.</param>
/// <param name="RejectedByUserId">Id người dùng Admin đã từ chối.</param>
/// <param name="RejectedAt">Thời điểm từ chối.</param>
public sealed record CourseRejectionDto(Guid CourseRejectionId, Guid CourseId, string RejectionReason, Guid RejectedByUserId, DateTimeOffset RejectedAt);
