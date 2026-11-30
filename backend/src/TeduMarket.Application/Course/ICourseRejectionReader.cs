namespace TeduMarket.Application.Course;

/// <summary>Cổng đọc phía Application; Infrastructure cài đặt bằng Dapper.</summary>
public interface ICourseRejectionReader
{
    /// <summary>Mọi Lần từ chối của khóa, mới nhất trước.</summary>
    Task<IReadOnlyList<CourseRejectionDto>> ListByCourseAsync(Guid courseId, CancellationToken cancellationToken);
}
