using System.Text.Json;

namespace TeduMarket.Domain.Course;

/// <summary>Một Bài học trong <see cref="CourseSnapshot"/>.</summary>
public sealed record LessonSnapshot(Guid LessonId, string LessonTitle, int LessonOrder, bool IsPreview);

/// <summary>Nội dung Khóa học tại lúc được duyệt: thông tin, giá, Category, thumbnail và các Bài học theo thứ tự.</summary>
public sealed record CourseSnapshot(
    Guid CourseId,
    Guid InstructorProfileId,
    Guid CategoryId,
    string Title,
    string Slug,
    string? Description,
    decimal Price,
    string? ThumbnailKey,
    IReadOnlyList<LessonSnapshot> Lessons);

/// <summary>
/// Bản đã duyệt gần nhất của một Khóa học (FR-22, FR-49): snapshot JSONB bất biến, mỗi khóa tối đa một dòng.
/// Chỉ thay nguyên cả snapshot (khi Admin duyệt, Admin đăng, hoặc Admin sửa khóa Đã đăng); không sửa từng phần.
/// </summary>
public sealed class LastApprovedVersion
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    private LastApprovedVersion()
    {
    }

    /// <summary>Id Khóa học; vừa là khóa chính vừa là khóa ngoại (quan hệ 1-1).</summary>
    public Guid CourseId { get; private set; }

    /// <summary>JSON của <see cref="CourseSnapshot"/>.</summary>
    public string Snapshot { get; private set; } = string.Empty;

    public DateTimeOffset ApprovedAt { get; private set; }

    public static LastApprovedVersion Capture(Course course, IEnumerable<Lesson> lessons, DateTimeOffset approvedAt)
    {
        var version = new LastApprovedVersion { CourseId = course.CourseId };
        version.Replace(course, lessons, approvedAt);
        return version;
    }

    /// <summary>Thay snapshot bằng nội dung hiện tại của khóa.</summary>
    public void Replace(Course course, IEnumerable<Lesson> lessons, DateTimeOffset approvedAt)
    {
        if (course.CourseId != CourseId)
        {
            throw new Common.DomainException("INVALID_LAST_APPROVED_VERSION", "Bản đã duyệt gần nhất chỉ thay bằng nội dung của đúng Khóa học đó");
        }

        var snapshot = new CourseSnapshot(
            course.CourseId,
            course.InstructorProfileId,
            course.CategoryId,
            course.Title,
            course.Slug,
            course.Description,
            course.Price,
            course.ThumbnailKey,
            [.. lessons.OrderBy(lesson => lesson.LessonOrder).Select(lesson => new LessonSnapshot(lesson.LessonId, lesson.LessonTitle, lesson.LessonOrder, lesson.IsPreview))]);
        Snapshot = JsonSerializer.Serialize(snapshot, _jsonOptions);
        ApprovedAt = approvedAt;
    }

    public CourseSnapshot ReadSnapshot() =>
        JsonSerializer.Deserialize<CourseSnapshot>(Snapshot, _jsonOptions)
        ?? throw new Common.DomainException("INVALID_LAST_APPROVED_VERSION", "Snapshot bản đã duyệt gần nhất không đọc được");
}
