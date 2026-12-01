namespace TeduMarket.Application.Course;

/// <summary>Cổng đọc phía Application; Infrastructure cài đặt bằng Dapper.</summary>
public interface ILessonReader
{
    /// <summary>Mọi Bài học của khóa, xếp theo thứ tự, kèm cờ xem thử và trạng thái xử lý Video.</summary>
    Task<IReadOnlyList<LessonListItemDto>> ListByCourseAsync(Guid courseId, CancellationToken cancellationToken);
}
