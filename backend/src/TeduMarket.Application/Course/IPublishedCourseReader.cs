using TeduMarket.Application.Common.Paging;

namespace TeduMarket.Application.Course;

/// <summary>Các cách sắp xếp danh sách Khóa học Đã đăng.</summary>
public static class PublishedCourseSorts
{
    /// <summary>Khóa tạo gần đây nhất trước (mặc định).</summary>
    public const string Newest = "newest";

    public const string PriceAscending = "priceAsc";

    public const string PriceDescending = "priceDesc";

    /// <summary>Khớp từ khóa tốt nhất trước (mặc định khi có từ khóa); không có từ khóa thì như <see cref="Newest"/>.</summary>
    public const string Relevance = "relevance";

    public static readonly IReadOnlyList<string> All = [Newest, PriceAscending, PriceDescending, Relevance];
}

/// <summary>Cổng đọc truy vấn công khai phía Application; Infrastructure cài đặt bằng Dapper, chỉ đọc khóa <c>Published</c> từ Bản đã duyệt gần nhất.</summary>
public interface IPublishedCourseReader
{
    /// <summary>
    /// Khóa Đã đăng, lọc theo Category (bỏ trống thì lấy hết), tìm full-text trong tiêu đề, mô tả và tiêu đề bài học của Bản đã duyệt gần nhất
    /// (<paramref name="searchQuery"/> là kết quả của <see cref="PublishedCourseSearch.ToPrefixQuery"/>, <c>null</c> thì không tìm; gõ không dấu vẫn khớp),
    /// sắp xếp theo <see cref="PublishedCourseSorts"/>.
    /// </summary>
    Task<PagedResult<PublishedCourseSummaryDto>> ListAsync(Guid? categoryId, string? searchQuery, string sort, int pageNumber, int pageSize, CancellationToken cancellationToken);

    /// <summary>Chi tiết khóa Đã đăng theo Slug; <c>null</c> khi không có hoặc khóa không còn Đã đăng.</summary>
    Task<PublishedCourseDetailDto?> FindBySlugAsync(string slug, CancellationToken cancellationToken);
}
