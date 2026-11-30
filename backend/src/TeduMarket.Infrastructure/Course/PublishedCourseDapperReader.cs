using System.Text.Json;
using Dapper;
using Npgsql;
using TeduMarket.Application.Common.Paging;
using TeduMarket.Application.Course;
using TeduMarket.Domain.Course;

namespace TeduMarket.Infrastructure.Course;

/// <summary>
/// Truy vấn công khai (FR-01, FR-02): chỉ khóa <c>Published</c>, nội dung đọc từ snapshot của <c>last_approved_versions</c>
/// (khóa chờ duyệt lại hoặc bị từ chối không lọt vào); Hồ sơ Instructor đọc bản mới nhất. Hằng SQL nối từ hằng, không nối dữ liệu người dùng.
/// </summary>
internal sealed class PublishedCourseDapperReader(NpgsqlDataSource dataSource, IThumbnailStorage thumbnailStorage) : IPublishedCourseReader
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    private const string _fromSql = """
        FROM courses c
        JOIN last_approved_versions v ON v.course_id = c.course_id
        LEFT JOIN categories cat ON cat.category_id = (v.snapshot->>'categoryId')::uuid
        LEFT JOIN instructor_profiles p ON p.instructor_profile_id = (v.snapshot->>'instructorProfileId')::uuid
        WHERE c.status = 'Published'
        """;

    private const string _categoryFilterSql = " AND (@CategoryId::uuid IS NULL OR (v.snapshot->>'categoryId')::uuid = @CategoryId)";

    // Cột search_vector (migration AddCourseSearchVector) đã bỏ dấu; chuỗi tsquery (chỉ gồm từ chữ/số nối AND, khớp tiền tố, xem
    // PublishedCourseSearch) bỏ dấu bằng cùng hàm rồi truyền như tham số, không nối vào SQL.
    private const string _searchQuerySql = "to_tsquery('simple', f_unaccent(@SearchQuery))";

    private const string _searchFilterSql = " AND (@SearchQuery::text IS NULL OR v.search_vector @@ " + _searchQuerySql + ")";

    private const string _countSql = "SELECT COUNT(*) " + _fromSql + _categoryFilterSql + _searchFilterSql;

    private const string _listSelectSql = """
        SELECT c.course_id AS CourseId,
               v.snapshot->>'title' AS Title,
               v.snapshot->>'slug' AS Slug,
               (v.snapshot->>'price')::numeric AS Price,
               v.snapshot->>'thumbnailKey' AS ThumbnailKey,
               (v.snapshot->>'categoryId')::uuid AS CategoryId,
               COALESCE(cat.name, '') AS CategoryName,
               (v.snapshot->>'instructorProfileId')::uuid AS InstructorProfileId,
               p.display_name AS InstructorDisplayName
        """;

    private const string _page = " LIMIT @PageSize OFFSET @Offset";

    private const string _listNewestSql = _listSelectSql + " " + _fromSql + _categoryFilterSql + _searchFilterSql
        + " ORDER BY c.created_at DESC, c.course_id DESC" + _page;

    private const string _listRelevanceSql = _listSelectSql + " " + _fromSql + _categoryFilterSql + _searchFilterSql
        + " ORDER BY ts_rank(v.search_vector, " + _searchQuerySql + ") DESC, c.created_at DESC, c.course_id DESC" + _page;

    private const string _listPriceAscendingSql = _listSelectSql + " " + _fromSql + _categoryFilterSql + _searchFilterSql
        + " ORDER BY (v.snapshot->>'price')::numeric ASC, c.created_at DESC, c.course_id DESC" + _page;

    private const string _listPriceDescendingSql = _listSelectSql + " " + _fromSql + _categoryFilterSql + _searchFilterSql
        + " ORDER BY (v.snapshot->>'price')::numeric DESC, c.created_at DESC, c.course_id DESC" + _page;

    private const string _detailSql = """
        SELECT c.course_id AS CourseId,
               v.snapshot->>'title' AS Title,
               v.snapshot->>'slug' AS Slug,
               v.snapshot->>'description' AS Description,
               (v.snapshot->>'price')::numeric AS Price,
               v.snapshot->>'thumbnailKey' AS ThumbnailKey,
               (v.snapshot->>'categoryId')::uuid AS CategoryId,
               COALESCE(cat.name, '') AS CategoryName,
               (v.snapshot->>'instructorProfileId')::uuid AS InstructorProfileId,
               p.display_name AS InstructorDisplayName,
               p.biography AS InstructorBiography,
               p.avatar_url AS InstructorAvatarUrl,
               (v.snapshot->'lessons')::text AS LessonsJson
        FROM courses c
        JOIN last_approved_versions v ON v.course_id = c.course_id
        LEFT JOIN categories cat ON cat.category_id = (v.snapshot->>'categoryId')::uuid
        LEFT JOIN instructor_profiles p ON p.instructor_profile_id = (v.snapshot->>'instructorProfileId')::uuid
        WHERE c.status = 'Published' AND v.snapshot->>'slug' = @Slug
        """;

    public async Task<PagedResult<PublishedCourseSummaryDto>> ListAsync(
        Guid? categoryId, string? searchQuery, string sort, int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        var listSql = sort switch
        {
            PublishedCourseSorts.PriceAscending => _listPriceAscendingSql,
            PublishedCourseSorts.PriceDescending => _listPriceDescendingSql,
            PublishedCourseSorts.Relevance when searchQuery is not null => _listRelevanceSql,
            _ => _listNewestSql,
        };
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var totalCount = await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(_countSql, new { CategoryId = categoryId, SearchQuery = searchQuery }, cancellationToken: cancellationToken));
        var rows = await connection.QueryAsync<SummaryRow>(new CommandDefinition(
            listSql,
            new { CategoryId = categoryId, SearchQuery = searchQuery, PageSize = pageSize, Offset = (pageNumber - 1) * pageSize },
            cancellationToken: cancellationToken));
        var items = rows.Select(row => new PublishedCourseSummaryDto(
            row.CourseId,
            row.Title,
            row.Slug,
            row.Price,
            ToThumbnailUrl(row.ThumbnailKey),
            row.CategoryId,
            row.CategoryName,
            row.InstructorProfileId,
            row.InstructorDisplayName)).ToList();
        return new PagedResult<PublishedCourseSummaryDto>(items, pageNumber, pageSize, totalCount);
    }

    public async Task<PublishedCourseDetailDto?> FindBySlugAsync(string slug, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<DetailRow>(
            new CommandDefinition(_detailSql, new { Slug = slug }, cancellationToken: cancellationToken));
        if (row is null)
        {
            return null;
        }

        var lessons = (JsonSerializer.Deserialize<List<LessonSnapshot>>(row.LessonsJson, _jsonOptions) ?? [])
            .OrderBy(lesson => lesson.LessonOrder)
            .Select(lesson => new PublishedLessonDto(lesson.LessonId, lesson.LessonTitle, lesson.LessonOrder, lesson.IsPreview))
            .ToList();
        return new PublishedCourseDetailDto(
            row.CourseId,
            row.Title,
            row.Slug,
            row.Description,
            row.Price,
            ToThumbnailUrl(row.ThumbnailKey),
            row.CategoryId,
            row.CategoryName,
            new PublishedCourseInstructorDto(row.InstructorProfileId, row.InstructorDisplayName, row.InstructorBiography, row.InstructorAvatarUrl),
            lessons);
    }

    private string? ToThumbnailUrl(string? thumbnailKey) =>
        thumbnailKey is null ? null : thumbnailStorage.GetPublicUrl(thumbnailKey);

    private class SummaryRow
    {
        public Guid CourseId { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Slug { get; set; } = string.Empty;

        public decimal Price { get; set; }

        public string? ThumbnailKey { get; set; }

        public Guid CategoryId { get; set; }

        public string CategoryName { get; set; } = string.Empty;

        public Guid InstructorProfileId { get; set; }

        public string? InstructorDisplayName { get; set; }
    }

    private sealed class DetailRow : SummaryRow
    {
        public string? Description { get; set; }

        public string? InstructorBiography { get; set; }

        public string? InstructorAvatarUrl { get; set; }

        public string LessonsJson { get; set; } = "[]";
    }
}
