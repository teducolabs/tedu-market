namespace TeduMarket.Domain.Course;

/// <summary>Trạng thái vòng đời Khóa học: Chưa đăng → Chờ duyệt → Đã đăng hoặc Bị từ chối (FR-21, FR-36, FR-49, FR-51).</summary>
public enum CourseStatus
{
    /// <summary>Chưa đăng: khóa mới tạo hoặc chưa gửi duyệt, không hiện công khai.</summary>
    Draft,

    /// <summary>Chờ duyệt (khóa học): đã gửi duyệt, cần ít nhất 1 Bài học; ẩn với Khách.</summary>
    PendingApproval,

    /// <summary>Đã đăng: Admin duyệt (hoặc Admin tự đăng) và hiện ở danh sách công khai.</summary>
    Published,

    /// <summary>Bị từ chối: Admin từ chối kèm Lý do từ chối; Instructor xem lý do và Gửi lại.</summary>
    Rejected,
}
