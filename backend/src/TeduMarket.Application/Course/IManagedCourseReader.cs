using TeduMarket.Application.Common.Paging;

namespace TeduMarket.Application.Course;

/// <summary>Các cách sắp xếp danh sách Khóa học trong App quản trị.</summary>
public static class ManagedCourseSorts
{
    /// <summary>Khóa tạo gần đây nhất trước (mặc định).</summary>
    public const string Newest = "newest";

    public const string TitleAscending = "titleAsc";

    public const string TitleDescending = "titleDesc";

    public const string PriceAscending = "priceAsc";

    public const string PriceDescending = "priceDesc";

    public const string StatusAscending = "statusAsc";

    public const string StatusDescending = "statusDesc";

    public const string UpdatedAscending = "updatedAsc";

    public const string UpdatedDescending = "updatedDesc";

    public static readonly IReadOnlyList<string> All =
    [
        Newest, TitleAscending, TitleDescending, PriceAscending, PriceDescending,
        StatusAscending, StatusDescending, UpdatedAscending, UpdatedDescending,
    ];
}

/// <summary>Cổng đọc danh sách Khóa học cho App quản trị; Infrastructure cài đặt bằng Dapper.</summary>
public interface IManagedCourseReader
{
    /// <summary>
    /// Khóa ở mọi trạng thái; <paramref name="instructorProfileId"/> có giá trị thì chỉ khóa của Hồ sơ Instructor đó, <c>null</c> thì lấy mọi khóa.
    /// <paramref name="status"/> lọc theo trạng thái, <paramref name="searchText"/> lọc theo Tiêu đề khóa học chứa chuỗi (không phân biệt hoa thường, gõ không dấu vẫn khớp),
    /// <c>null</c> thì không lọc; <paramref name="sort"/> theo <see cref="ManagedCourseSorts"/>.
    /// </summary>
    Task<PagedResult<ManagedCourseSummaryDto>> ListAsync(
        Guid? instructorProfileId, string? status, string? searchText, string sort, int pageNumber, int pageSize, CancellationToken cancellationToken);
}
