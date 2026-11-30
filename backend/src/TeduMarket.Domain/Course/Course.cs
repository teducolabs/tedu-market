namespace TeduMarket.Domain.Course;

/// <summary>Khóa học: sản phẩm bán, thuộc 1 Instructor (qua Hồ sơ Instructor) và 1 Category (FR-19).</summary>
public sealed class Course
{
    public const int TitleMaxLength = 200;
    public const int DescriptionMaxLength = 5000;
    public const int SlugMaxLength = 120;
    public const int ThumbnailKeyMaxLength = 200;
    public const int RejectionReasonMaxLength = 1000;

    /// <summary>Giá lớn nhất lưu được trong cột <c>numeric(18,0)</c>.</summary>
    public const decimal PriceMax = 999_999_999_999_999_999m;

    private Course()
    {
    }

    public Guid CourseId { get; private set; }

    /// <summary>Id Hồ sơ Instructor sở hữu khóa; không đổi sau khi tạo.</summary>
    public Guid InstructorProfileId { get; private set; }

    public Guid CategoryId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    /// <summary>Đường dẫn công khai, sinh lúc tạo từ tiêu đề và không đổi khi sửa tiêu đề.</summary>
    public string Slug { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public decimal Price { get; private set; }

    /// <summary>Khóa đối tượng thumbnail trong kho lưu trữ; <c>null</c> khi chưa có thumbnail.</summary>
    public string? ThumbnailKey { get; private set; }

    public CourseStatus Status { get; private set; }

    /// <summary>Lý do Admin từ chối; có giá trị khi <see cref="CourseStatus.Rejected"/>, <c>null</c> ở trạng thái khác.</summary>
    public string? RejectionReason { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? UpdatedAt { get; private set; }

    /// <summary>Tạo khóa mới ở trạng thái <see cref="CourseStatus.Draft"/>.</summary>
    public static Course Create(
        Guid instructorProfileId, Guid categoryId, string? title, string slug, string? description, decimal price, DateTimeOffset createdAt)
    {
        if (instructorProfileId == Guid.Empty)
        {
            throw new Common.DomainException("INVALID_COURSE", "Khóa học phải thuộc một Instructor");
        }

        if (string.IsNullOrWhiteSpace(slug) || slug.Length > SlugMaxLength)
        {
            throw new Common.DomainException("INVALID_COURSE", $"Slug bắt buộc, tối đa {SlugMaxLength} ký tự");
        }

        var course = new Course
        {
            Slug = slug,
            CourseId = Guid.CreateVersion7(),
            InstructorProfileId = instructorProfileId,
            Status = CourseStatus.Draft,
            CreatedAt = createdAt,
        };
        course.Apply(categoryId, title, description, price);
        return course;
    }

    /// <summary>Thay toàn bộ thông tin, giá và Category; không đổi chủ khóa và trạng thái.</summary>
    public void Update(Guid categoryId, string? title, string? description, decimal price, DateTimeOffset updatedAt)
    {
        Apply(categoryId, title, description, price);
        UpdatedAt = updatedAt;
    }

    /// <summary>Gắn thumbnail đã tải lên kho lưu trữ; thay thumbnail cũ nếu có.</summary>
    public void SetThumbnail(string? thumbnailKey, DateTimeOffset updatedAt)
    {
        if (string.IsNullOrWhiteSpace(thumbnailKey) || thumbnailKey.Length > ThumbnailKeyMaxLength)
        {
            throw new Common.DomainException("INVALID_COURSE", $"Khóa thumbnail bắt buộc, tối đa {ThumbnailKeyMaxLength} ký tự");
        }

        ThumbnailKey = thumbnailKey;
        UpdatedAt = updatedAt;
    }

    /// <summary>
    /// Gửi duyệt khóa Chưa đăng: cần ít nhất 1 Bài học (FR-21). Instructor → Chờ duyệt; Admin tự đăng nên bỏ qua bước duyệt → Đã đăng (FR-36).
    /// </summary>
    public void Submit(int lessonCount, bool publishedDirectly, DateTimeOffset updatedAt)
    {
        EnsureStatus(CourseStatus.Draft, "Chỉ khóa Chưa đăng mới gửi duyệt được");
        EnsureHasLesson(lessonCount);
        Status = publishedDirectly ? CourseStatus.Published : CourseStatus.PendingApproval;
        UpdatedAt = updatedAt;
    }

    /// <summary>Gửi lại khóa Bị từ chối: về Chờ duyệt (khóa học) (FR-51).</summary>
    public void Resubmit(int lessonCount, DateTimeOffset updatedAt)
    {
        EnsureStatus(CourseStatus.Rejected, "Chỉ khóa Bị từ chối mới gửi lại được");
        EnsureHasLesson(lessonCount);
        Status = CourseStatus.PendingApproval;
        RejectionReason = null;
        UpdatedAt = updatedAt;
    }

    /// <summary>Admin duyệt khóa đang chờ: khóa thành Đã đăng (FR-36).</summary>
    public void Approve(DateTimeOffset updatedAt)
    {
        EnsureStatus(CourseStatus.PendingApproval, "Chỉ khóa Chờ duyệt mới duyệt được");
        Status = CourseStatus.Published;
        RejectionReason = null;
        UpdatedAt = updatedAt;
    }

    /// <summary>Admin từ chối khóa đang chờ, Lý do từ chối bắt buộc (FR-49).</summary>
    public void Reject(string? rejectionReason, DateTimeOffset updatedAt)
    {
        EnsureStatus(CourseStatus.PendingApproval, "Chỉ khóa Chờ duyệt mới từ chối được");
        var trimmed = rejectionReason?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > RejectionReasonMaxLength)
        {
            throw new Common.DomainException("INVALID_COURSE", $"Lý do từ chối bắt buộc, tối đa {RejectionReasonMaxLength} ký tự");
        }

        Status = CourseStatus.Rejected;
        RejectionReason = trimmed;
        UpdatedAt = updatedAt;
    }

    /// <summary>Instructor sửa khóa Đã đăng: khóa về Chờ duyệt (khóa học), khách không thấy cho đến khi Admin duyệt lại (FR-22).</summary>
    public void ReturnToPendingApproval(DateTimeOffset updatedAt)
    {
        EnsureStatus(CourseStatus.Published, "Chỉ khóa Đã đăng mới chuyển lại Chờ duyệt được");
        Status = CourseStatus.PendingApproval;
        UpdatedAt = updatedAt;
    }

    private void EnsureStatus(CourseStatus expected, string message)
    {
        if (Status != expected)
        {
            throw new Common.DomainException("INVALID_COURSE_STATUS", message);
        }
    }

    private static void EnsureHasLesson(int lessonCount)
    {
        if (lessonCount < 1)
        {
            throw new Common.DomainException("COURSE_HAS_NO_LESSON", "Khóa học cần ít nhất 1 Bài học mới gửi duyệt được");
        }
    }

    private void Apply(Guid categoryId, string? title, string? description, decimal price)
    {
        var trimmedTitle = title?.Trim();
        if (string.IsNullOrEmpty(trimmedTitle) || trimmedTitle.Length > TitleMaxLength)
        {
            throw new Common.DomainException("INVALID_COURSE", $"Tiêu đề khóa học bắt buộc, tối đa {TitleMaxLength} ký tự");
        }

        var trimmedDescription = description?.Trim();
        if (trimmedDescription is { Length: > DescriptionMaxLength })
        {
            throw new Common.DomainException("INVALID_COURSE", $"Mô tả khóa học tối đa {DescriptionMaxLength} ký tự");
        }

        if (categoryId == Guid.Empty)
        {
            throw new Common.DomainException("INVALID_COURSE", "Khóa học phải thuộc một Category");
        }

        if (price < 0 || price > PriceMax || price != decimal.Truncate(price))
        {
            throw new Common.DomainException("INVALID_COURSE", "Giá phải là số nguyên không âm");
        }

        CategoryId = categoryId;
        Title = trimmedTitle;
        Description = string.IsNullOrEmpty(trimmedDescription) ? null : trimmedDescription;
        Price = price;
    }
}
