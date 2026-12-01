using System.ComponentModel;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using TeduMarket.Api.IntegrationTests.Common;
using TeduMarket.Api.IntegrationTests.Identity;
using TeduMarket.Domain.Identity;
using TeduMarket.Domain.Video;
using TeduMarket.Infrastructure.Persistence;
using TeduMarket.Infrastructure.Video;
using VideoAggregate = TeduMarket.Domain.Video.Video;

namespace TeduMarket.Api.IntegrationTests.Video;

/// <summary>Luồng: worker ffmpeg mã hóa Video đang xử lý thành HLS AES-128, đặt Sẵn sàng hoặc Lỗi, giới hạn song song (T39, FR-35, NFR-12, NFR-21).</summary>
[Trait("Category", "Integration")]
[Collection(PostgresTestGroup.Name)]
public sealed class VideoEncodingTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
{
    private static readonly byte[] _mp4Bytes = [0, 0, 0, 0x20, (byte)'f', (byte)'t', (byte)'y', (byte)'p', (byte)'i', (byte)'s', (byte)'o', (byte)'m', 0, 0, 0, 0];

    private readonly string _videoRoot = Path.Combine(Path.GetTempPath(), $"tedu-video-{Guid.NewGuid():N}");
    private readonly FakeFfmpegRunner _ffmpeg = new();
    private IdentityTestHost? _host;
    private HttpClient? _owner;
    private Guid _courseId;

    private IdentityTestHost Host => _host!;

    private string EncodedRoot => Path.Combine(_videoRoot, "hls");

    public async Task InitializeAsync()
    {
        await StartHostAsync(maxParallelEncodings: 2);
    }

    public async Task DisposeAsync()
    {
        _owner?.Dispose();
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }
    }

    public void Dispose()
    {
        _host?.Dispose();
        if (Directory.Exists(_videoRoot))
        {
            Directory.Delete(_videoRoot, recursive: true);
        }
    }

    [Fact]
    public async Task Process_ValidMp4_BecomesReadyWithEncryptedPlaylistAndKeyAsync()
    {
        // Arrange
        var lessonId = await CreateLessonWithVideoAsync();
        var processor = Host.Services.GetRequiredService<VideoEncodingProcessor>();

        // Act
        var processed = await processor.ProcessPendingAsync(CancellationToken.None);

        // Assert
        Assert.Equal(1, processed);
        var video = await FindVideoAsync(lessonId);
        Assert.Equal(VideoProcessingStatus.Ready, video!.VideoProcessingStatus);
        var directory = Path.Combine(EncodedRoot, Path.GetFileNameWithoutExtension(video.SourceFileName));
        Assert.True(File.Exists(Path.Combine(directory, "playlist.m3u8")));
        Assert.Equal(16, (await File.ReadAllBytesAsync(Path.Combine(directory, "key.bin"))).Length);
        Assert.False(File.Exists(Path.Combine(directory, "key.info")));
        Assert.True(File.Exists(Path.Combine(_videoRoot, "sources", video.SourceFileName)));
    }

    [Fact]
    public async Task Process_ValidMp4_RunsFfmpegWithArgumentListAndEncryptionAsync()
    {
        // Arrange
        await CreateLessonWithVideoAsync();
        var processor = Host.Services.GetRequiredService<VideoEncodingProcessor>();

        // Act
        await processor.ProcessPendingAsync(CancellationToken.None);

        // Assert
        var arguments = Assert.Single(_ffmpeg.Calls);
        Assert.Contains("-hls_key_info_file", arguments);
        Assert.Equal("4", arguments[arguments.ToList().IndexOf("-hls_time") + 1]);
        Assert.Equal("hls", arguments[arguments.ToList().IndexOf("-f") + 1]);
        Assert.Equal("-i", arguments[arguments.ToList().IndexOf("-i")]);
        Assert.StartsWith(Path.Combine(_videoRoot, "sources"), arguments[arguments.ToList().IndexOf("-i") + 1], StringComparison.Ordinal);
        Assert.DoesNotContain(arguments, argument => argument.Contains("sh -c", StringComparison.Ordinal));
        Assert.EndsWith("playlist.m3u8", arguments[^1], StringComparison.Ordinal);
        Assert.StartsWith(EncodedRoot, arguments[^1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task Process_FfmpegExitsWithError_BecomesFailedAndApiKeepsWorkingAsync()
    {
        // Arrange
        var lessonId = await CreateLessonWithVideoAsync();
        _ffmpeg.Behavior = (_, _) => Task.FromResult(new FfmpegResult(1, TimedOut: false, "Invalid data found when processing input"));
        var processor = Host.Services.GetRequiredService<VideoEncodingProcessor>();

        // Act
        await processor.ProcessPendingAsync(CancellationToken.None);

        // Assert
        var video = await FindVideoAsync(lessonId);
        Assert.Equal(VideoProcessingStatus.Failed, video!.VideoProcessingStatus);
        Assert.False(Directory.Exists(Path.Combine(EncodedRoot, Path.GetFileNameWithoutExtension(video.SourceFileName))));
        var response = await _owner!.GetAsync($"/api/v1/courses/{_courseId}/lessons/{lessonId}/video");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Failed", body.GetProperty("videoProcessingStatus").GetString());
        Assert.Equal(0, await processor.ProcessPendingAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Process_FfmpegCannotStart_BecomesFailedAndOtherVideoStillReadyAsync()
    {
        // Arrange
        var failingLessonId = await CreateLessonWithVideoAsync();
        var readyLessonId = await CreateLessonWithVideoAsync();
        var first = true;
        _ffmpeg.Behavior = (arguments, token) =>
        {
            var isFirst = Interlocked.Exchange(ref first, false);
            return isFirst ? throw new Win32Exception("ffmpeg không tồn tại") : FakeFfmpegRunner.WriteOutputAsync(arguments);
        };
        await using var scope = Host.Services.CreateAsyncScope();
        var processor = scope.ServiceProvider.GetRequiredService<VideoEncodingProcessor>();

        // Act
        await processor.ProcessPendingAsync(CancellationToken.None);

        // Assert
        var statuses = new[] { (await FindVideoAsync(failingLessonId))!.VideoProcessingStatus, (await FindVideoAsync(readyLessonId))!.VideoProcessingStatus };
        Assert.Contains(VideoProcessingStatus.Failed, statuses);
        Assert.Contains(VideoProcessingStatus.Ready, statuses);
    }

    [Fact]
    public async Task Process_FfmpegTimesOut_BecomesFailedAsync()
    {
        // Arrange
        var lessonId = await CreateLessonWithVideoAsync();
        _ffmpeg.Behavior = (_, _) => Task.FromResult(new FfmpegResult(-1, TimedOut: true, string.Empty));
        var processor = Host.Services.GetRequiredService<VideoEncodingProcessor>();

        // Act
        await processor.ProcessPendingAsync(CancellationToken.None);

        // Assert
        Assert.Equal(VideoProcessingStatus.Failed, (await FindVideoAsync(lessonId))!.VideoProcessingStatus);
    }

    [Fact]
    public async Task Process_ExitZeroButNoPlaylist_BecomesFailedAsync()
    {
        // Arrange
        var lessonId = await CreateLessonWithVideoAsync();
        _ffmpeg.Behavior = (_, _) => Task.FromResult(new FfmpegResult(0, TimedOut: false, string.Empty));
        var processor = Host.Services.GetRequiredService<VideoEncodingProcessor>();

        // Act
        await processor.ProcessPendingAsync(CancellationToken.None);

        // Assert
        Assert.Equal(VideoProcessingStatus.Failed, (await FindVideoAsync(lessonId))!.VideoProcessingStatus);
    }

    [Fact]
    public async Task Process_SourceFileMissing_BecomesFailedWithoutRunningFfmpegAsync()
    {
        // Arrange
        var lessonId = await CreateLessonWithVideoAsync();
        File.Delete(Directory.GetFiles(Path.Combine(_videoRoot, "sources")).Single());
        var processor = Host.Services.GetRequiredService<VideoEncodingProcessor>();

        // Act
        await processor.ProcessPendingAsync(CancellationToken.None);

        // Assert
        Assert.Equal(VideoProcessingStatus.Failed, (await FindVideoAsync(lessonId))!.VideoProcessingStatus);
        Assert.Empty(_ffmpeg.Calls);
    }

    [Fact]
    public async Task Process_ManyVideos_RunsAtMostConfiguredParallelEncodingsAsync()
    {
        // Arrange
        var lessonIds = new List<Guid>();
        for (var index = 0; index < 5; index++)
        {
            lessonIds.Add(await CreateLessonWithVideoAsync());
        }

        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var limitReached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var running = 0;
        var maxRunning = 0;
        _ffmpeg.Behavior = async (arguments, token) =>
        {
            var current = Interlocked.Increment(ref running);
            InterlockedMax(ref maxRunning, current);
            if (current >= 2)
            {
                limitReached.TrySetResult();
            }

            await release.Task.WaitAsync(token);
            Interlocked.Decrement(ref running);
            return await FakeFfmpegRunner.WriteOutputAsync(arguments);
        };
        var processor = Host.Services.GetRequiredService<VideoEncodingProcessor>();

        // Act
        var processing = processor.ProcessPendingAsync(CancellationToken.None);
        await limitReached.Task.WaitAsync(TimeSpan.FromSeconds(30));
        release.SetResult();
        await processing;

        // Assert
        Assert.Equal(2, maxRunning);
        foreach (var lessonId in lessonIds)
        {
            Assert.Equal(VideoProcessingStatus.Ready, (await FindVideoAsync(lessonId))!.VideoProcessingStatus);
        }
    }

    [Fact]
    public async Task Process_VideoReplacedWhileEncoding_KeepsNewUploadProcessingAndDropsStaleOutputAsync()
    {
        // Arrange
        var lessonId = await CreateLessonWithVideoAsync();
        var oldSource = (await FindVideoAsync(lessonId))!.SourceFileName;
        _ffmpeg.Behavior = async (arguments, token) =>
        {
            var upload = await PutVideoAsync(lessonId, [.. _mp4Bytes, 9]);
            upload.EnsureSuccessStatusCode();
            return await FakeFfmpegRunner.WriteOutputAsync(arguments);
        };
        var processor = Host.Services.GetRequiredService<VideoEncodingProcessor>();

        // Act
        await processor.ProcessPendingAsync(CancellationToken.None);

        // Assert
        var video = await FindVideoAsync(lessonId);
        Assert.Equal(VideoProcessingStatus.Processing, video!.VideoProcessingStatus);
        Assert.NotEqual(oldSource, video.SourceFileName);
        Assert.False(Directory.Exists(Path.Combine(EncodedRoot, Path.GetFileNameWithoutExtension(oldSource))));
    }

    [Fact]
    public async Task Upload_ReplacesReadyVideo_DeletesPreviousEncodedOutputAsync()
    {
        // Arrange
        var lessonId = await CreateLessonWithVideoAsync();
        var processor = Host.Services.GetRequiredService<VideoEncodingProcessor>();
        await processor.ProcessPendingAsync(CancellationToken.None);
        var oldSource = (await FindVideoAsync(lessonId))!.SourceFileName;
        var oldDirectory = Path.Combine(EncodedRoot, Path.GetFileNameWithoutExtension(oldSource));
        Assert.True(Directory.Exists(oldDirectory));

        // Act
        var response = await PutVideoAsync(lessonId, [.. _mp4Bytes, 1]);

        // Assert
        response.EnsureSuccessStatusCode();
        Assert.False(Directory.Exists(oldDirectory));
        Assert.Equal(VideoProcessingStatus.Processing, (await FindVideoAsync(lessonId))!.VideoProcessingStatus);
    }

    private static void InterlockedMax(ref int target, int value)
    {
        int seen;
        do
        {
            seen = Volatile.Read(ref target);
        }
        while (value > seen && Interlocked.CompareExchange(ref target, value, seen) != seen);
    }

    private async Task StartHostAsync(int maxParallelEncodings)
    {
        _host = new IdentityTestHost(await postgres.CreateDatabaseAsync(), videoRoot: _videoRoot, ffmpeg: _ffmpeg, maxParallelEncodings: maxParallelEncodings);
        await _host.RegisterSampleClientAsync();
        var instructor = await Host.CreateUserAsync(RoleNames.Student);
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        (await admin.PostAsync($"/api/v1/users/{instructor}/instructor-approval", content: null)).EnsureSuccessStatusCode();
        var category = await admin.PostAsJsonAsync("/api/v1/categories", new { name = $"Lập trình {Guid.NewGuid():N}" });
        category.EnsureSuccessStatusCode();
        var categoryId = (await category.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("categoryId").GetGuid();
        _owner = await CreateAuthorizedClientAsync(instructor);
        var course = await _owner.PostAsJsonAsync("/api/v1/courses", new { categoryId, title = "Khóa mẫu", price = 100000 });
        course.EnsureSuccessStatusCode();
        _courseId = (await course.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("courseId").GetGuid();
    }

    private async Task<Guid> CreateLessonWithVideoAsync()
    {
        var lesson = await _owner!.PostAsJsonAsync($"/api/v1/courses/{_courseId}/lessons", new { lessonTitle = $"Bài {Guid.NewGuid():N}" });
        lesson.EnsureSuccessStatusCode();
        var lessonId = (await lesson.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("lessonId").GetGuid();
        (await PutVideoAsync(lessonId, _mp4Bytes)).EnsureSuccessStatusCode();
        return lessonId;
    }

    private Task<HttpResponseMessage> PutVideoAsync(Guid lessonId, byte[] content)
    {
        var body = new ByteArrayContent(content);
        body.Headers.ContentType = new MediaTypeHeaderValue("video/mp4");
        return _owner!.PutAsync($"/api/v1/courses/{_courseId}/lessons/{lessonId}/video?fileName=bai.mp4", body);
    }

    private async Task<VideoAggregate?> FindVideoAsync(Guid lessonId)
    {
        await using var scope = Host.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return dbContext.Set<VideoAggregate>().SingleOrDefault(video => video.LessonId == lessonId);
    }

    private async Task<HttpClient> CreateAuthorizedClientAsync(Guid userId)
    {
        var tokens = await Host.LoginAsync(userId);
        var client = Host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.GetProperty("access_token").GetString());
        return client;
    }

    /// <summary>ffmpeg giả: mặc định ghi playlist và một segment vào thư mục đích (tham số cuối) rồi thoát mã 0; test thay <see cref="Behavior"/> để mô phỏng lỗi.</summary>
    private sealed class FakeFfmpegRunner : IFfmpegRunner
    {
        private readonly List<IReadOnlyList<string>> _calls = [];

        public Func<IReadOnlyList<string>, CancellationToken, Task<FfmpegResult>>? Behavior { get; set; }

        public IReadOnlyList<IReadOnlyList<string>> Calls
        {
            get
            {
                lock (_calls)
                {
                    return [.. _calls];
                }
            }
        }

        public Task<FfmpegResult> RunAsync(IReadOnlyList<string> arguments, TimeSpan timeout, CancellationToken cancellationToken)
        {
            lock (_calls)
            {
                _calls.Add(arguments);
            }

            return Behavior is null ? WriteOutputAsync(arguments) : Behavior(arguments, cancellationToken);
        }

        public static async Task<FfmpegResult> WriteOutputAsync(IReadOnlyList<string> arguments)
        {
            var playlist = arguments[^1];
            await File.WriteAllTextAsync(playlist, "#EXTM3U\n#EXT-X-ENDLIST\n");
            await File.WriteAllBytesAsync(Path.Combine(Path.GetDirectoryName(playlist)!, "segment00000.ts"), [1, 2, 3]);
            return new FfmpegResult(0, TimedOut: false, string.Empty);
        }
    }
}
