using Dapper;
using Npgsql;
using TeduMarket.Application.Common.Paging;
using TeduMarket.Application.Course;

namespace TeduMarket.Infrastructure.Course;

/// <summary>Danh sách Khóa học của App quản trị: đọc bản mới nhất trong bảng <c>courses</c> (không phải snapshot), mọi trạng thái.</summary>
internal sealed class ManagedCourseDapperReader(NpgsqlDataSource dataSource, IThumbnailStorage thumbnailStorage) : IManagedCourseReader
{
    private const string _fromSql = """
        FROM courses c
        LEFT JOIN categories cat ON cat.category_id = c.category_id
        LEFT JOIN instructor_profiles p ON p.instructor_profile_id = c.instructor_profile_id
        WHERE (@InstructorProfileId::uuid IS NULL OR c.instructor_profile_id = @InstructorProfileId)
          AND (@Status::text IS NULL OR c.status = @Status)
          AND (@SearchPattern::text IS NULL OR f_unaccent(lower(c.title)) LIKE f_unaccent(lower(@SearchPattern)) ESCAPE '\')
        """;

    private const string _countSql = "SELECT COUNT(*) " + _fromSql;

    private const string _listSelectSql = """
        SELECT c.course_id AS CourseId,
               c.title AS Title,
               c.slug AS Slug,
               c.price AS Price,
               c.status AS Status,
               c.thumbnail_key AS ThumbnailKey,
               c.category_id AS CategoryId,
               COALESCE(cat.name, '') AS CategoryName,
               c.instructor_profile_id AS InstructorProfileId,
               p.display_name AS InstructorDisplayName,
               COALESCE(c.updated_at, c.created_at) AS UpdatedAt
        """;

    private const string _tieBreak = ", c.created_at DESC, c.course_id DESC LIMIT @PageSize OFFSET @Offset";

    private const string _listNewestSql = _listSelectSql + " " + _fromSql + " ORDER BY c.created_at DESC, c.course_id DESC LIMIT @PageSize OFFSET @Offset";

    private const string _listTitleAscendingSql = _listSelectSql + " " + _fromSql + " ORDER BY c.title ASC" + _tieBreak;

    private const string _listTitleDescendingSql = _listSelectSql + " " + _fromSql + " ORDER BY c.title DESC" + _tieBreak;

    private const string _listPriceAscendingSql = _listSelectSql + " " + _fromSql + " ORDER BY c.price ASC" + _tieBreak;

    private const string _listPriceDescendingSql = _listSelectSql + " " + _fromSql + " ORDER BY c.price DESC" + _tieBreak;

    private const string _listStatusAscendingSql = _listSelectSql + " " + _fromSql + " ORDER BY c.status ASC" + _tieBreak;

    private const string _listStatusDescendingSql = _listSelectSql + " " + _fromSql + " ORDER BY c.status DESC" + _tieBreak;

    private const string _listUpdatedAscendingSql = _listSelectSql + " " + _fromSql + " ORDER BY COALESCE(c.updated_at, c.created_at) ASC" + _tieBreak;

    private const string _listUpdatedDescendingSql = _listSelectSql + " " + _fromSql + " ORDER BY COALESCE(c.updated_at, c.created_at) DESC" + _tieBreak;

    public async Task<PagedResult<ManagedCourseSummaryDto>> ListAsync(
        Guid? instructorProfileId, string? status, string? searchText, string sort, int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        var listSql = sort switch
        {
            ManagedCourseSorts.TitleAscending => _listTitleAscendingSql,
            ManagedCourseSorts.TitleDescending => _listTitleDescendingSql,
            ManagedCourseSorts.PriceAscending => _listPriceAscendingSql,
            ManagedCourseSorts.PriceDescending => _listPriceDescendingSql,
            ManagedCourseSorts.StatusAscending => _listStatusAscendingSql,
            ManagedCourseSorts.StatusDescending => _listStatusDescendingSql,
            ManagedCourseSorts.UpdatedAscending => _listUpdatedAscendingSql,
            ManagedCourseSorts.UpdatedDescending => _listUpdatedDescendingSql,
            _ => _listNewestSql,
        };

        // Ký tự đại diện của LIKE trong từ khóa bị vô hiệu bằng '\'; từ khóa vẫn chỉ đi vào SQL qua tham số.
        var searchPattern = searchText is null
            ? null
            : "%" + searchText.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "\\%", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal) + "%";
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var totalCount = await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(_countSql, new { InstructorProfileId = instructorProfileId, Status = status, SearchPattern = searchPattern }, cancellationToken: cancellationToken));
        var rows = await connection.QueryAsync<Row>(new CommandDefinition(
            listSql,
            new { InstructorProfileId = instructorProfileId, Status = status, SearchPattern = searchPattern, PageSize = pageSize, Offset = (pageNumber - 1) * pageSize },
            cancellationToken: cancellationToken));
        var items = rows.Select(row => new ManagedCourseSummaryDto(
            row.CourseId,
            row.Title,
            row.Slug,
            row.Price,
            row.Status,
            row.ThumbnailKey is null ? null : thumbnailStorage.GetPublicUrl(row.ThumbnailKey),
            row.CategoryId,
            row.CategoryName,
            row.InstructorProfileId,
            row.InstructorDisplayName,
            row.UpdatedAt)).ToList();
        return new PagedResult<ManagedCourseSummaryDto>(items, pageNumber, pageSize, totalCount);
    }

    private sealed class Row
    {
        public Guid CourseId { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Slug { get; set; } = string.Empty;

        public decimal Price { get; set; }

        public string Status { get; set; } = string.Empty;

        public string? ThumbnailKey { get; set; }

        public Guid CategoryId { get; set; }

        public string CategoryName { get; set; } = string.Empty;

        public Guid InstructorProfileId { get; set; }

        public string? InstructorDisplayName { get; set; }

        public DateTimeOffset UpdatedAt { get; set; }
    }
}
