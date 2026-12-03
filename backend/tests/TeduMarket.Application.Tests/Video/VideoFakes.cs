using TeduMarket.Application.Video;
using TeduMarket.Domain.Video;
using VideoAggregate = TeduMarket.Domain.Video.Video;

namespace TeduMarket.Application.Tests.Video;

internal sealed class FakeVideoRepository(VideoAggregate? existing = null) : IVideoRepository
{
    private VideoAggregate? _stored = existing;

    public List<VideoAggregate> Added { get; } = [];

    public void Add(VideoAggregate video)
    {
        Added.Add(video);
        _stored = video;
    }

    public Task<VideoAggregate?> FindByLessonAsync(Guid lessonId, CancellationToken cancellationToken) =>
        Task.FromResult(_stored is not null && _stored.LessonId == lessonId ? _stored : null);
}

internal sealed class FakeVideoReader(VideoDto? video, VideoSourceDto? source = null, IReadOnlyDictionary<Guid, string>? statuses = null) : IVideoReader
{
    public Task<IReadOnlyDictionary<Guid, string>> ListStatusesByLessonsAsync(IReadOnlyCollection<Guid> lessonIds, CancellationToken cancellationToken) =>
        Task.FromResult(statuses ?? new Dictionary<Guid, string>());

    public Task<VideoDto?> FindByLessonAsync(Guid lessonId, CancellationToken cancellationToken) => Task.FromResult(video);

    public Task<VideoSourceDto?> FindSourceByLessonAsync(Guid lessonId, CancellationToken cancellationToken) => Task.FromResult(source);
}

/// <summary>Cấp Token phát giả: giá trị là <c>token-</c> + tên thư mục HLS; chỉ chấp nhận đúng token đã cấp.</summary>
internal sealed class FakePlaybackTokenService(DateTimeOffset expiresAt) : IPlaybackTokenService
{
    public const string ValidToken = "token-hop-le";

    public const string DirectoryName = "thu-muc-hls";

    public List<string> Issued { get; } = [];

    public PlaybackToken Issue(string encodedDirectoryName)
    {
        Issued.Add(encodedDirectoryName);
        return new PlaybackToken($"token-{encodedDirectoryName}", expiresAt);
    }

    public string? ReadEncodedDirectoryName(string token) => token == ValidToken ? DirectoryName : null;
}

internal sealed class FakePlaybackFileLocator(PlaybackFileLocation? location) : IPlaybackFileLocator
{
    public (string Directory, string File)? Requested { get; private set; }

    public PlaybackFileLocation? Locate(string encodedDirectoryName, string fileName)
    {
        Requested = (encodedDirectoryName, fileName);
        return location;
    }
}

/// <summary>Kho lưu trữ trong bộ nhớ: ghi nhận file đã ghi và đã xóa.</summary>
internal sealed class FakeVideoStorage : IVideoStorage
{
    public Dictionary<string, RecordingStream> Written { get; } = [];

    public List<string> Deleted { get; } = [];

    public List<string> DeletedEncoded { get; } = [];

    public Stream OpenSourceWrite(string sourceFileName)
    {
        var stream = new RecordingStream();
        Written[sourceFileName] = stream;
        return stream;
    }

    public Task DeleteSourceAsync(string sourceFileName, CancellationToken cancellationToken)
    {
        Deleted.Add(sourceFileName);
        Written.Remove(sourceFileName);
        return Task.CompletedTask;
    }

    public Task DeleteEncodedAsync(string sourceFileName, CancellationToken cancellationToken)
    {
        DeletedEncoded.Add(sourceFileName);
        return Task.CompletedTask;
    }

    /// <summary>Luồng ghi chỉ đếm số byte (không giữ nội dung) để test giới hạn 1 GB không tốn bộ nhớ.</summary>
    internal sealed class RecordingStream : Stream
    {
        public long WrittenLength { get; private set; }

        public override bool CanRead => false;

        public override bool CanSeek => false;

        public override bool CanWrite => true;

        public override long Length => WrittenLength;

        public override long Position
        {
            get => WrittenLength;
            set => throw new NotSupportedException();
        }

        public override void Write(byte[] buffer, int offset, int count) => WrittenLength += count;

        public override void Write(ReadOnlySpan<byte> buffer) => WrittenLength += buffer.Length;

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();
    }
}

internal sealed class ThrowingUnitOfWork : TeduMarket.Domain.Common.IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken) => throw new InvalidOperationException("lỗi lưu giả");
}

/// <summary>Luồng không biết trước độ dài, mô phỏng thân request vượt giới hạn mà không cấp 1 GB bộ nhớ.</summary>
internal sealed class EndlessMp4Stream(long totalBytes) : Stream
{
    private static readonly byte[] _header = [0, 0, 0, 0x18, (byte)'f', (byte)'t', (byte)'y', (byte)'p'];

    private long _position;

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => _position;
        set => throw new NotSupportedException();
    }

    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    public override int Read(Span<byte> buffer)
    {
        var count = (int)Math.Min(buffer.Length, totalBytes - _position);
        var target = buffer[..count];
        target.Clear();
        if (_position < _header.Length)
        {
            var headerPart = _header.AsSpan((int)_position, Math.Min(_header.Length - (int)_position, count));
            headerPart.CopyTo(target);
        }

        _position += count;
        return count;
    }

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}

internal sealed class FakeVideoErrorReportRepository : IVideoErrorReportRepository
{
    public List<VideoErrorReport> Added { get; } = [];

    public void Add(VideoErrorReport report) => Added.Add(report);
}

/// <summary>Reader giả: <c>Added</c> của repository giả coi như đã lưu; <see cref="Existing"/> là báo lỗi có từ trước.</summary>
internal sealed class FakeVideoErrorReportReader(FakeVideoErrorReportRepository repository) : IVideoErrorReportReader
{
    public List<VideoErrorReport> Existing { get; } = [];

    public int ListCalls { get; private set; }

    private IEnumerable<VideoErrorReport> All => Existing.Concat(repository.Added);

    public Task<bool> ExistsAsync(Guid studentId, Guid lessonId, CancellationToken cancellationToken) =>
        Task.FromResult(All.Any(report => report.StudentId == studentId && report.LessonId == lessonId));

    public Task<VideoErrorReportDto?> FindAsync(Guid studentId, Guid lessonId, CancellationToken cancellationToken) =>
        Task.FromResult(All.Where(report => report.StudentId == studentId && report.LessonId == lessonId).Select(ToDto).FirstOrDefault());

    public Task<TeduMarket.Application.Common.Paging.PagedResult<VideoErrorReportDto>> ListAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        ListCalls++;
        return Task.FromResult(new TeduMarket.Application.Common.Paging.PagedResult<VideoErrorReportDto>([.. All.Select(ToDto)], pageNumber, pageSize, All.Count()));
    }

    private static VideoErrorReportDto ToDto(VideoErrorReport report) =>
        new(report.VideoErrorReportId, report.LessonId, "Bài", Guid.NewGuid(), "Khóa", report.StudentId, null, "Failed", report.CreatedAt);
}
