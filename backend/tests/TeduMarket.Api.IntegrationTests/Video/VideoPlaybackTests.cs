using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using TeduMarket.Api.IntegrationTests.Common;
using TeduMarket.Api.IntegrationTests.Identity;
using TeduMarket.Domain.Identity;
using TeduMarket.Infrastructure.Persistence;
using EnrollmentAggregate = TeduMarket.Domain.Enrollment.Enrollment;
using VideoAggregate = TeduMarket.Domain.Video.Video;

namespace TeduMarket.Api.IntegrationTests.Video;

/// <summary>Luồng: xin Token phát rồi tải playlist, khóa, segment qua API; Khách chỉ xem Bài học xem thử, người chưa mua bị từ chối (T56, FR-16, FR-34, FR-46, NFR-21).</summary>
[Trait("Category", "Integration")]
[Collection(PostgresTestGroup.Name)]
public sealed class VideoPlaybackTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
{
    private const string _accelPrefix = "/protected-video/";
    private static readonly byte[] _mp4Bytes = [0, 0, 0, 0x20, (byte)'f', (byte)'t', (byte)'y', (byte)'p', (byte)'i', (byte)'s', (byte)'o', (byte)'m', 0, 0, 0, 0];
    private static readonly byte[] _keyBytes = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16];
    private static readonly byte[] _segmentBytes = [0x47, 0x40, 0x00, 0x10, 9, 9, 9];

    private readonly string _videoRoot = Path.Combine(Path.GetTempPath(), $"tedu-playback-{Guid.NewGuid():N}");
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 3, 0, 0, 0, TimeSpan.Zero));
    private IdentityTestHost? _host;

    private IdentityTestHost Host => _host!;

    public async Task InitializeAsync()
    {
        _host = new IdentityTestHost(await postgres.CreateDatabaseAsync(), clock: _clock, videoRoot: _videoRoot);
        await _host.RegisterSampleClientAsync();
    }

    public async Task DisposeAsync()
    {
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
    public async Task Playback_GuestOnPreviewLesson_ServesPlaylistKeyAndSegmentWithoutAuthorizationAsync()
    {
        // Arrange
        var scenario = await CreateScenarioAsync();
        using var guest = Host.CreateClient();

        // Act
        var tokenResponse = await guest.PostAsync(TokenUrl(scenario.CourseId, scenario.PreviewLessonId), content: null);
        var playlistUrl = (await tokenResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("playlistUrl").GetString()!;
        var playlist = await guest.GetAsync(playlistUrl);
        var key = await guest.GetAsync(Sibling(playlistUrl, "key.bin"));
        var segment = await guest.GetAsync(Sibling(playlistUrl, "segment00000.ts"));

        // Assert
        Assert.Equal(HttpStatusCode.OK, tokenResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, playlist.StatusCode);
        Assert.Equal("application/vnd.apple.mpegurl", playlist.Content.Headers.ContentType!.MediaType);
        Assert.Contains("URI=\"key.bin\"", await playlist.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Equal(_keyBytes, await key.Content.ReadAsByteArrayAsync());
        Assert.Equal("no-store", key.Headers.CacheControl!.ToString());
        Assert.Equal("video/mp2t", segment.Content.Headers.ContentType!.MediaType);
        Assert.Equal(_segmentBytes, await segment.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Playback_GuestOnNonPreviewLesson_IsForbiddenAsync()
    {
        // Arrange
        var scenario = await CreateScenarioAsync();
        using var guest = Host.CreateClient();

        // Act
        var response = await guest.PostAsync(TokenUrl(scenario.CourseId, scenario.PaidLessonId), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Playback_StudentWithoutEnrollmentOnPaidLesson_IsForbiddenButPreviewIsAllowedAsync()
    {
        // Arrange
        var scenario = await CreateScenarioAsync();
        using var student = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Student));

        // Act
        var paid = await student.PostAsync(TokenUrl(scenario.CourseId, scenario.PaidLessonId), content: null);
        var preview = await student.PostAsync(TokenUrl(scenario.CourseId, scenario.PreviewLessonId), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, paid.StatusCode);
        Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
    }

    [Fact]
    public async Task Playback_StudentWithEnrollment_PlaysPaidLessonAsync()
    {
        // Arrange
        var scenario = await CreateScenarioAsync();
        var studentId = await Host.CreateUserAsync(RoleNames.Student);
        await AddEnrollmentAsync(studentId, scenario.CourseId);
        using var student = await CreateClientAsync(studentId);

        // Act
        var tokenResponse = await student.PostAsync(TokenUrl(scenario.CourseId, scenario.PaidLessonId), content: null);
        var playlistUrl = (await tokenResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("playlistUrl").GetString()!;
        using var anonymous = Host.CreateClient();
        var playlist = await anonymous.GetAsync(playlistUrl);

        // Assert
        Assert.Equal(HttpStatusCode.OK, tokenResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, playlist.StatusCode);
    }

    [Fact]
    public async Task Playback_OwnerAndAdminOnPaidLesson_AreAllowedAndOtherInstructorIsNotAsync()
    {
        // Arrange
        var scenario = await CreateScenarioAsync();
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        using var otherInstructor = await CreateClientAsync(await CreateInstructorAsync());

        // Act
        var byOwner = await scenario.Owner.PostAsync(TokenUrl(scenario.CourseId, scenario.PaidLessonId), content: null);
        var byAdmin = await admin.PostAsync(TokenUrl(scenario.CourseId, scenario.PaidLessonId), content: null);
        var byOther = await otherInstructor.PostAsync(TokenUrl(scenario.CourseId, scenario.PaidLessonId), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, byOwner.StatusCode);
        Assert.Equal(HttpStatusCode.OK, byAdmin.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, byOther.StatusCode);
    }

    [Fact]
    public async Task Playback_VideoStillProcessing_ReturnsVideoNotReadyAsync()
    {
        // Arrange
        var scenario = await CreateScenarioAsync();
        await SetStatusAsync(scenario.PreviewLessonId, "Processing");
        using var guest = Host.CreateClient();

        // Act
        var response = await guest.PostAsync(TokenUrl(scenario.CourseId, scenario.PreviewLessonId), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("VIDEO_NOT_READY", body.GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task Learning_GuestAndEnrolledStudent_SeeLessonsWithVideoStatusAsync()
    {
        // Arrange
        var scenario = await CreateScenarioAsync();
        await SetStatusAsync(scenario.PaidLessonId, "Failed");
        var studentId = await Host.CreateUserAsync(RoleNames.Student);
        await AddEnrollmentAsync(studentId, scenario.CourseId);
        using var student = await CreateClientAsync(studentId);
        using var guest = Host.CreateClient();

        // Act
        var byGuest = await guest.GetFromJsonAsync<JsonElement>($"/api/v1/courses/{scenario.CourseId}/learning");
        var byStudent = await student.GetFromJsonAsync<JsonElement>($"/api/v1/courses/{scenario.CourseId}/learning");

        // Assert
        Assert.False(byGuest.GetProperty("hasEnrollment").GetBoolean());
        Assert.True(byStudent.GetProperty("hasEnrollment").GetBoolean());
        var lessons = byStudent.GetProperty("lessons");
        Assert.Equal(2, lessons.GetArrayLength());
        Assert.Equal("Ready", lessons[0].GetProperty("videoProcessingStatus").GetString());
        Assert.Equal("Failed", lessons[1].GetProperty("videoProcessingStatus").GetString());
        Assert.False(lessons[1].GetProperty("hasReportedVideoError").GetBoolean());

        // Act
        (await student.PostAsync($"/api/v1/courses/{scenario.CourseId}/lessons/{scenario.PaidLessonId}/video-error-reports", content: null)).EnsureSuccessStatusCode();
        var afterReport = await student.GetFromJsonAsync<JsonElement>($"/api/v1/courses/{scenario.CourseId}/learning");

        // Assert
        Assert.True(afterReport.GetProperty("lessons")[1].GetProperty("hasReportedVideoError").GetBoolean());
    }

    [Fact]
    public async Task Learning_UnknownCourse_IsNotFoundAsync()
    {
        // Arrange
        using var guest = Host.CreateClient();

        // Act
        var response = await guest.GetAsync($"/api/v1/courses/{Guid.NewGuid()}/learning");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task File_ForgedOrMissingToken_IsForbiddenAsync()
    {
        // Arrange
        var scenario = await CreateScenarioAsync();
        using var guest = Host.CreateClient();
        var genuine = await GetPlaylistUrlAsync(guest, scenario.CourseId, scenario.PreviewLessonId);
        var tampered = genuine.Replace("/video-playback/", "/video-playback/x", StringComparison.Ordinal);

        // Act
        var forged = await guest.GetAsync("/api/v1/video-playback/khong-phai-token/playlist.m3u8");
        var modified = await guest.GetAsync(tampered);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, forged.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, modified.StatusCode);
    }

    [Fact]
    public async Task File_TokenAfterLifetime_IsForbiddenAsync()
    {
        // Arrange
        var scenario = await CreateScenarioAsync();
        using var guest = Host.CreateClient();
        var playlistUrl = await GetPlaylistUrlAsync(guest, scenario.CourseId, scenario.PreviewLessonId);
        _clock.Advance(TimeSpan.FromHours(4) + TimeSpan.FromSeconds(1));

        // Act
        var response = await guest.GetAsync(playlistUrl);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("key.info")]
    [InlineData("..%2Fkey.bin")]
    [InlineData("..%2F..%2Fsources%2Fx.mp4")]
    [InlineData("segment99999.ts")]
    public async Task File_NotInAllowListOrMissing_IsNotFoundAsync(string fileName)
    {
        // Arrange
        var scenario = await CreateScenarioAsync();
        using var guest = Host.CreateClient();
        var playlistUrl = await GetPlaylistUrlAsync(guest, scenario.CourseId, scenario.PreviewLessonId);

        // Act
        var response = await guest.GetAsync(Sibling(playlistUrl, fileName));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task File_TokenOfOneLesson_CannotReadAnotherLessonDirectoryAsync()
    {
        // Arrange
        var scenario = await CreateScenarioAsync();
        using var guest = Host.CreateClient();
        var playlistUrl = await GetPlaylistUrlAsync(guest, scenario.CourseId, scenario.PreviewLessonId);
        var otherDirectory = HlsDirectoryOf(await FindVideoAsync(scenario.PaidLessonId));
        File.WriteAllBytes(Path.Combine(otherDirectory, "segment00007.ts"), _segmentBytes);

        // Act
        var response = await guest.GetAsync(Sibling(playlistUrl, "segment00007.ts"));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task File_WithAccelRedirectPrefix_ReturnsInternalRedirectInsteadOfBodyAsync()
    {
        // Arrange
        await using var host = new IdentityTestHost(await postgres.CreateDatabaseAsync(), videoRoot: _videoRoot, videoAccelRedirectPrefix: _accelPrefix);
        await host.RegisterSampleClientAsync();
        using var admin = await CreateClientAsync(host, await host.CreateUserAsync(RoleNames.Admin));
        var scenario = await CreateScenarioAsync(host);
        var tokenResponse = await admin.PostAsync(TokenUrl(scenario.CourseId, scenario.PaidLessonId), content: null);
        var playlistUrl = (await tokenResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("playlistUrl").GetString()!;
        var directoryName = Path.GetFileName(HlsDirectoryOf(await FindVideoAsync(host, scenario.PaidLessonId)));
        using var guest = host.CreateClient();

        // Act
        var response = await guest.GetAsync(playlistUrl);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal($"{_accelPrefix}hls/{directoryName}/playlist.m3u8", Assert.Single(response.Headers.GetValues("X-Accel-Redirect")));
        Assert.Equal("application/vnd.apple.mpegurl", response.Content.Headers.ContentType!.MediaType);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());
    }

    private static string TokenUrl(Guid courseId, Guid lessonId) => $"/api/v1/courses/{courseId}/lessons/{lessonId}/playback-token";

    /// <summary>Playlist, khóa và segment cùng thư mục nên đường dẫn của file khác là thay đoạn cuối.</summary>
    private static string Sibling(string playlistUrl, string fileName) => $"{playlistUrl[..(playlistUrl.LastIndexOf('/') + 1)]}{fileName}";

    private static async Task<string> GetPlaylistUrlAsync(HttpClient client, Guid courseId, Guid lessonId)
    {
        var response = await client.PostAsync(TokenUrl(courseId, lessonId), content: null);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("playlistUrl").GetString()!;
    }

    private Task<Scenario> CreateScenarioAsync() => CreateScenarioAsync(Host);

    /// <summary>Khóa Đã đăng có Bài 1 xem thử và Bài 2 phải mua, cả hai có Video Sẵn sàng kèm playlist, khóa và 1 segment trên đĩa.</summary>
    private async Task<Scenario> CreateScenarioAsync(IdentityTestHost host)
    {
        var instructorId = await CreateInstructorAsync(host);
        var owner = await CreateClientAsync(host, instructorId);
        using var admin = await CreateClientAsync(host, await host.CreateUserAsync(RoleNames.Admin));
        var category = await admin.PostAsJsonAsync("/api/v1/categories", new { name = $"Lập trình {Guid.NewGuid():N}" });
        var categoryId = (await category.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("categoryId").GetGuid();
        var course = await owner.PostAsJsonAsync("/api/v1/courses", new { categoryId, title = "Khóa phát video", price = 100000 });
        var courseId = (await course.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("courseId").GetGuid();
        var previewLessonId = await CreateLessonWithVideoAsync(host, owner, courseId, "Bài xem thử");
        var paidLessonId = await CreateLessonWithVideoAsync(host, owner, courseId, "Bài phải mua");
        (await owner.PutAsJsonAsync($"/api/v1/courses/{courseId}/lessons/{previewLessonId}/preview", new { isPreview = true })).EnsureSuccessStatusCode();
        (await owner.PostAsync($"/api/v1/courses/{courseId}/submission", content: null)).EnsureSuccessStatusCode();
        (await admin.PostAsync($"/api/v1/courses/{courseId}/approval", content: null)).EnsureSuccessStatusCode();
        return new Scenario(owner, courseId, previewLessonId, paidLessonId);
    }

    private async Task<Guid> CreateLessonWithVideoAsync(IdentityTestHost host, HttpClient owner, Guid courseId, string lessonTitle)
    {
        var lesson = await owner.PostAsJsonAsync($"/api/v1/courses/{courseId}/lessons", new { lessonTitle });
        var lessonId = (await lesson.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("lessonId").GetGuid();
        using var content = new ByteArrayContent(_mp4Bytes);
        (await owner.PutAsync($"/api/v1/courses/{courseId}/lessons/{lessonId}/video?fileName=bai.mp4", content)).EnsureSuccessStatusCode();
        await SetStatusAsync(host, lessonId, "Ready");
        var directory = HlsDirectoryOf(await FindVideoAsync(host, lessonId));
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "playlist.m3u8"), "#EXTM3U\n#EXT-X-KEY:METHOD=AES-128,URI=\"key.bin\"\n#EXTINF:4.0,\nsegment00000.ts\n#EXT-X-ENDLIST\n");
        File.WriteAllBytes(Path.Combine(directory, "key.bin"), _keyBytes);
        File.WriteAllBytes(Path.Combine(directory, "segment00000.ts"), _segmentBytes);
        File.WriteAllText(Path.Combine(directory, "key.info"), "key.bin\n/secret/path/key.bin\n");
        return lessonId;
    }

    private string HlsDirectoryOf(VideoAggregate video) =>
        Path.Combine(_videoRoot, "hls", Path.GetFileNameWithoutExtension(video.SourceFileName));

    private Task SetStatusAsync(Guid lessonId, string status) => SetStatusAsync(Host, lessonId, status);

    private static async Task SetStatusAsync(IdentityTestHost host, Guid lessonId, string status)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlAsync($"UPDATE videos SET video_processing_status = {status} WHERE lesson_id = {lessonId}");
    }

    private Task<VideoAggregate> FindVideoAsync(Guid lessonId) => FindVideoAsync(Host, lessonId);

    private static async Task<VideoAggregate> FindVideoAsync(IdentityTestHost host, Guid lessonId)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await dbContext.Set<VideoAggregate>().AsNoTracking().SingleAsync(video => video.LessonId == lessonId);
    }

    private async Task AddEnrollmentAsync(Guid studentId, Guid courseId)
    {
        await using var scope = Host.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        dbContext.Set<EnrollmentAggregate>().Add(EnrollmentAggregate.Create(studentId, courseId, _clock.GetUtcNow()));
        await dbContext.SaveChangesAsync();
    }

    private Task<Guid> CreateInstructorAsync() => CreateInstructorAsync(Host);

    private static async Task<Guid> CreateInstructorAsync(IdentityTestHost host)
    {
        var userId = await host.CreateUserAsync(RoleNames.Student);
        using var admin = await CreateClientAsync(host, await host.CreateUserAsync(RoleNames.Admin));
        (await admin.PostAsync($"/api/v1/users/{userId}/instructor-approval", content: null)).EnsureSuccessStatusCode();
        return userId;
    }

    private Task<HttpClient> CreateClientAsync(Guid userId) => CreateClientAsync(Host, userId);

    private static async Task<HttpClient> CreateClientAsync(IdentityTestHost host, Guid userId)
    {
        var tokens = await host.LoginAsync(userId);
        var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.GetProperty("access_token").GetString());
        return client;
    }

    private sealed record Scenario(HttpClient Owner, Guid CourseId, Guid PreviewLessonId, Guid PaidLessonId);
}
