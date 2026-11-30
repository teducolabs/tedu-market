namespace TeduMarket.Application.Course;

/// <summary>Dòng của danh sách Khóa học trong App quản trị; đọc từ bản mới nhất của khóa, mọi trạng thái.</summary>
/// <param name="CourseId">Id Khóa học.</param>
/// <param name="Title">Tiêu đề khóa học.</param>
/// <param name="Slug">Slug khóa học.</param>
/// <param name="Price">Giá niêm yết.</param>
/// <param name="Status">Tên trạng thái vòng đời (<c>Draft</c>, <c>PendingApproval</c>, <c>Published</c>, <c>Rejected</c>).</param>
/// <param name="ThumbnailUrl">Url thumbnail; <c>null</c> khi chưa có.</param>
/// <param name="CategoryId">Id Category.</param>
/// <param name="CategoryName">Tên Category.</param>
/// <param name="InstructorProfileId">Id Hồ sơ Instructor sở hữu khóa.</param>
/// <param name="InstructorDisplayName">Tên hiển thị của Instructor; <c>null</c> khi chưa cập nhật lần nào.</param>
/// <param name="UpdatedAt">Lần sửa gần nhất; chưa sửa lần nào thì là lúc tạo.</param>
public sealed record ManagedCourseSummaryDto(
    Guid CourseId,
    string Title,
    string Slug,
    decimal Price,
    string Status,
    string? ThumbnailUrl,
    Guid CategoryId,
    string CategoryName,
    Guid InstructorProfileId,
    string? InstructorDisplayName,
    DateTimeOffset UpdatedAt);
