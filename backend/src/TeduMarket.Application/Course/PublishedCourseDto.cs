namespace TeduMarket.Application.Course;

/// <summary>Khóa học Đã đăng trong danh sách công khai; mọi giá trị đọc từ Bản đã duyệt gần nhất, riêng Hồ sơ Instructor luôn là bản mới nhất.</summary>
/// <param name="CourseId">Id Khóa học.</param>
/// <param name="Title">Tiêu đề khóa học.</param>
/// <param name="Slug">Slug dùng trong <c>/courses/[slug]</c>.</param>
/// <param name="Price">Giá niêm yết.</param>
/// <param name="ThumbnailUrl">Url thumbnail; <c>null</c> khi chưa có.</param>
/// <param name="CategoryId">Id Category.</param>
/// <param name="CategoryName">Tên Category; rỗng khi Category của bản đã duyệt đã bị xóa.</param>
/// <param name="InstructorProfileId">Id Hồ sơ Instructor của khóa.</param>
/// <param name="InstructorDisplayName">Tên hiển thị của Instructor; <c>null</c> khi chưa cập nhật lần nào.</param>
public sealed record PublishedCourseSummaryDto(
    Guid CourseId,
    string Title,
    string Slug,
    decimal Price,
    string? ThumbnailUrl,
    Guid CategoryId,
    string CategoryName,
    Guid InstructorProfileId,
    string? InstructorDisplayName);

/// <summary>Hồ sơ Instructor hiển thị trên Chi tiết khóa học.</summary>
/// <param name="InstructorProfileId">Id Hồ sơ Instructor.</param>
/// <param name="DisplayName">Tên hiển thị; <c>null</c> khi chưa cập nhật lần nào.</param>
/// <param name="Biography">Giới thiệu.</param>
/// <param name="AvatarUrl">Url ảnh đại diện.</param>
public sealed record PublishedCourseInstructorDto(Guid InstructorProfileId, string? DisplayName, string? Biography, string? AvatarUrl);

/// <summary>Bài học trong Chi tiết khóa học; chỉ có thông tin hiển thị, không có video.</summary>
/// <param name="LessonId">Id Bài học.</param>
/// <param name="LessonTitle">Tiêu đề bài học.</param>
/// <param name="LessonOrder">Thứ tự trong khóa, từ 1.</param>
/// <param name="IsPreview">Có phải Bài học xem thử hay không (hiện nhãn Xem thử).</param>
public sealed record PublishedLessonDto(Guid LessonId, string LessonTitle, int LessonOrder, bool IsPreview);

/// <summary>Chi tiết khóa học công khai: thông tin, giá, Bài học theo thứ tự và Instructor.</summary>
/// <param name="CourseId">Id Khóa học.</param>
/// <param name="Title">Tiêu đề khóa học.</param>
/// <param name="Slug">Slug của khóa.</param>
/// <param name="Description">Mô tả khóa học.</param>
/// <param name="Price">Giá niêm yết.</param>
/// <param name="ThumbnailUrl">Url thumbnail; <c>null</c> khi chưa có.</param>
/// <param name="CategoryId">Id Category.</param>
/// <param name="CategoryName">Tên Category; rỗng khi Category của bản đã duyệt đã bị xóa.</param>
/// <param name="Instructor">Hồ sơ Instructor của khóa.</param>
/// <param name="Lessons">Bài học theo thứ tự.</param>
public sealed record PublishedCourseDetailDto(
    Guid CourseId,
    string Title,
    string Slug,
    string? Description,
    decimal Price,
    string? ThumbnailUrl,
    Guid CategoryId,
    string CategoryName,
    PublishedCourseInstructorDto Instructor,
    IReadOnlyList<PublishedLessonDto> Lessons);
