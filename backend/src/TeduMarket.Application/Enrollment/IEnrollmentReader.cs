namespace TeduMarket.Application.Enrollment;

/// <summary>Cổng đọc Enrollment phía Application (Dapper); Cart, Order, Video và Course hỏi quyền sở hữu qua đây (6.3).</summary>
public interface IEnrollmentReader
{
    /// <summary>Học viên đã có Enrollment của Khóa học chưa.</summary>
    Task<bool> ExistsAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken);

    /// <summary>Khóa học đã có Enrollment của bất kỳ Học viên nào chưa.</summary>
    Task<bool> HasAnyForCourseAsync(Guid courseId, CancellationToken cancellationToken);

    /// <summary>Khóa học của tôi: chỉ khóa của <paramref name="studentId"/>, mới ghi danh trước.</summary>
    Task<IReadOnlyList<MyCourseDto>> ListMyCoursesAsync(Guid studentId, CancellationToken cancellationToken);
}
