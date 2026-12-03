using Dapper;
using Npgsql;
using TeduMarket.Application.Video;

namespace TeduMarket.Infrastructure.Video;

internal sealed class VideoDapperReader(NpgsqlDataSource dataSource) : IVideoReader
{
    private const string _findSql = """
        SELECT v.video_id AS VideoId,
               v.lesson_id AS LessonId,
               v.video_processing_status AS VideoProcessingStatus,
               v.size_bytes AS SizeBytes
        FROM videos v
        WHERE v.lesson_id = @LessonId
        """;

    private const string _findSourceSql = """
        SELECT v.video_processing_status AS VideoProcessingStatus,
               v.source_file_name AS SourceFileName
        FROM videos v
        WHERE v.lesson_id = @LessonId
        """;

    private const string _listStatusesSql = """
        SELECT v.lesson_id AS LessonId,
               v.video_processing_status AS VideoProcessingStatus
        FROM videos v
        WHERE v.lesson_id = ANY(@LessonIds)
        """;

    public async Task<IReadOnlyDictionary<Guid, string>> ListStatusesByLessonsAsync(IReadOnlyCollection<Guid> lessonIds, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<StatusRow>(
            new CommandDefinition(_listStatusesSql, new { LessonIds = lessonIds.ToArray() }, cancellationToken: cancellationToken));
        return rows.ToDictionary(row => row.LessonId, row => row.VideoProcessingStatus);
    }

    public async Task<VideoSourceDto?> FindSourceByLessonAsync(Guid lessonId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<SourceRow>(
            new CommandDefinition(_findSourceSql, new { LessonId = lessonId }, cancellationToken: cancellationToken));
        return row is null ? null : new VideoSourceDto(row.VideoProcessingStatus, row.SourceFileName);
    }

    public async Task<VideoDto?> FindByLessonAsync(Guid lessonId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<Row>(
            new CommandDefinition(_findSql, new { LessonId = lessonId }, cancellationToken: cancellationToken));
        return row is null ? null : new VideoDto(row.VideoId, row.LessonId, row.VideoProcessingStatus, row.SizeBytes);
    }

    private sealed class Row
    {
        public Guid VideoId { get; set; }

        public Guid LessonId { get; set; }

        public string VideoProcessingStatus { get; set; } = string.Empty;

        public long SizeBytes { get; set; }
    }

    private sealed class SourceRow
    {
        public string VideoProcessingStatus { get; set; } = string.Empty;

        public string SourceFileName { get; set; } = string.Empty;
    }

    private sealed class StatusRow
    {
        public Guid LessonId { get; set; }

        public string VideoProcessingStatus { get; set; } = string.Empty;
    }
}
