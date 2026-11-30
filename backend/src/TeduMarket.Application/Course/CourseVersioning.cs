using TeduMarket.Application.Identity;
using TeduMarket.Domain.Course;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Course;

/// <summary>
/// Giữ Bản đã duyệt gần nhất (<see cref="LastApprovedVersion"/>) của Khóa học (FR-22, FR-49). Chỉ thao tác trên thực thể đang theo dõi;
/// người gọi tự lưu bằng <c>IUnitOfWork</c> để thay đổi nằm cùng một transaction với thay đổi khóa.
/// </summary>
public sealed class CourseVersioning(
    ICurrentUser currentUser,
    ILessonRepository lessonRepository,
    ILastApprovedVersionRepository versionRepository,
    TimeProvider timeProvider)
{
    /// <summary>Ghi snapshot nội dung hiện tại của khóa làm Bản đã duyệt gần nhất (thêm mới hoặc thay bản cũ).</summary>
    public async Task CaptureAsync(Domain.Course.Course course, IReadOnlyList<Lesson>? lessons, CancellationToken cancellationToken)
    {
        var current = lessons ?? await lessonRepository.ListByCourseAsync(course.CourseId, cancellationToken);
        var now = timeProvider.GetUtcNow();
        var existing = await versionRepository.FindByCourseAsync(course.CourseId, cancellationToken);
        if (existing is null)
        {
            versionRepository.Add(LastApprovedVersion.Capture(course, current, now));
        }
        else
        {
            existing.Replace(course, current, now);
        }
    }

    /// <summary>
    /// Gọi sau khi nội dung khóa (thông tin, thumbnail, Bài học) đổi. Khóa Đã đăng: Instructor sửa thì về Chờ duyệt (khóa học) và Bản đã duyệt gần nhất giữ nguyên;
    /// Admin sửa thì không cần duyệt nên snapshot được làm mới. Khóa ở trạng thái khác: không làm gì.
    /// <paramref name="lessons"/> là danh sách Bài học sau thay đổi; <c>null</c> thì đọc từ kho.
    /// </summary>
    public async Task OnContentChangedAsync(Domain.Course.Course course, IReadOnlyList<Lesson>? lessons, CancellationToken cancellationToken)
    {
        if (course.Status != CourseStatus.Published)
        {
            return;
        }

        if (currentUser.IsInRole(RoleNames.Admin))
        {
            await CaptureAsync(course, lessons, cancellationToken);
        }
        else
        {
            course.ReturnToPendingApproval(timeProvider.GetUtcNow());
        }
    }

    /// <summary>Khóa thumbnail này còn nằm trong Bản đã duyệt gần nhất không (ảnh còn phục vụ công khai nên chưa được xóa khỏi kho).</summary>
    public async Task<bool> IsThumbnailInLastApprovedVersionAsync(Guid courseId, string thumbnailKey, CancellationToken cancellationToken)
    {
        var existing = await versionRepository.FindByCourseAsync(courseId, cancellationToken);
        return existing?.ReadSnapshot().ThumbnailKey == thumbnailKey;
    }
}
