using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using TeduMarket.Api.IntegrationTests.Common;
using TeduMarket.Api.IntegrationTests.Identity;
using TeduMarket.Domain.Identity;
using TeduMarket.Domain.Video;
using TeduMarket.Infrastructure.Persistence;
using VideoAggregate = TeduMarket.Domain.Video.Video;

namespace TeduMarket.Api.IntegrationTests.Video;

/// <summary>Luồng: Instructor/Admin tải Video mp4 cho Bài học, chỉ nhận mp4 hợp lệ ≤ 1 GB, Video ở trạng thái đang xử lý (T38, FR-35, NFR-08).</summary>
[Trait("Category", "Integration")]
[Collection(PostgresTestGroup.Name)]
public sealed class VideoUploadTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
{
    private static readonly byte[] _mp4Bytes = [0, 0, 0, 0x20, (byte)'f', (byte)'t', (byte)'y', (byte)'p', (byte)'i', (byte)'s', (byte)'o', (byte)'m', 0, 0, 0, 0];

    private readonly string _videoRoot = Path.Combine(Path.GetTempPath(), $"tedu-video-{Guid.NewGuid():N}");
    private IdentityTestHost? _host;

    private IdentityTestHost Host => _host!;

    private string SourceDirectory => Path.Combine(_videoRoot, "sources");

    public async Task InitializeAsync()
    {
        _host = new IdentityTestHost(await postgres.CreateDatabaseAsync(), videoRoot: _videoRoot);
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
    public async Task Upload_OwnerSendsMp4_StoresGuidNamedFileAndVideoIsProcessingAsync()
    {
        // Arrange
        var (owner, courseId, lessonId) = await CreateOwnerWithLessonAsync();
        using var client = owner;

        // Act
        var response = await PutVideoAsync(client, courseId, lessonId, "bai-1.mp4", _mp4Bytes);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Processing", body.GetProperty("videoProcessingStatus").GetString());
        Assert.Equal(_mp4Bytes.Length, body.GetProperty("sizeBytes").GetInt64());
        var video = await FindVideoAsync(lessonId);
        Assert.Equal(VideoProcessingStatus.Processing, video!.VideoProcessingStatus);
        var file = Assert.Single(Directory.GetFiles(SourceDirectory));
        Assert.Equal(video.SourceFileName, Path.GetFileName(file));
        Assert.DoesNotContain("bai-1", file, StringComparison.Ordinal);
        Assert.Equal(_mp4Bytes, await File.ReadAllBytesAsync(file));
    }

    [Fact]
    public async Task Get_AfterUpload_ReturnsProcessingStatusAsync()
    {
        // Arrange
        var (owner, courseId, lessonId) = await CreateOwnerWithLessonAsync();
        using var client = owner;
        await PutVideoAsync(client, courseId, lessonId, "bai-1.mp4", _mp4Bytes);

        // Act
        var response = await client.GetAsync(VideoUrl(courseId, lessonId));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Processing", body.GetProperty("videoProcessingStatus").GetString());
        Assert.Equal(lessonId, body.GetProperty("lessonId").GetGuid());
    }

    [Fact]
    public async Task ListLessons_AfterUpload_ShowsVideoProcessingStatusOrNullWithoutVideoAsync()
    {
        // Arrange
        var (owner, courseId, lessonId) = await CreateOwnerWithLessonAsync();
        using var client = owner;
        var otherLesson = await client.PostAsJsonAsync($"/api/v1/courses/{courseId}/lessons", new { lessonTitle = "Bài không video" });
        Assert.Equal(HttpStatusCode.Created, otherLesson.StatusCode);
        await PutVideoAsync(client, courseId, lessonId, "bai-1.mp4", _mp4Bytes);

        // Act
        var response = await client.GetAsync($"/api/v1/courses/{courseId}/lessons");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var lessons = (await response.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToList();
        Assert.Equal(2, lessons.Count);
        Assert.Equal("Processing", lessons.Single(item => item.GetProperty("lessonId").GetGuid() == lessonId).GetProperty("videoProcessingStatus").GetString());
        Assert.Equal(JsonValueKind.Null, lessons.Single(item => item.GetProperty("lessonId").GetGuid() != lessonId).GetProperty("videoProcessingStatus").ValueKind);
    }

    [Fact]
    public async Task Get_LessonWithoutVideo_ReturnsNotFoundAsync()
    {
        // Arrange
        var (owner, courseId, lessonId) = await CreateOwnerWithLessonAsync();
        using var client = owner;

        // Act
        var response = await client.GetAsync(VideoUrl(courseId, lessonId));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Upload_AdminOnInstructorCourse_ReturnsOkAsync()
    {
        // Arrange
        var (owner, courseId, lessonId) = await CreateOwnerWithLessonAsync();
        owner.Dispose();
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var response = await PutVideoAsync(admin, courseId, lessonId, "bai-1.mp4", _mp4Bytes);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Upload_UploadAgain_ReplacesVideoAndRemovesOldFileAsync()
    {
        // Arrange
        var (owner, courseId, lessonId) = await CreateOwnerWithLessonAsync();
        using var client = owner;
        await PutVideoAsync(client, courseId, lessonId, "bai-1.mp4", _mp4Bytes);
        var firstFile = Assert.Single(Directory.GetFiles(SourceDirectory));

        // Act
        var response = await PutVideoAsync(client, courseId, lessonId, "bai-1-v2.mp4", [.. _mp4Bytes, 1, 2, 3]);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var secondFile = Assert.Single(Directory.GetFiles(SourceDirectory));
        Assert.NotEqual(firstFile, secondFile);
        Assert.Equal(_mp4Bytes.Length + 3, (await FindVideoAsync(lessonId))!.SizeBytes);
    }

    [Theory]
    [InlineData("bai-1.avi")]
    [InlineData("bai-1")]
    public async Task Upload_NotMp4Extension_ReturnsBadRequestAndStoresNothingAsync(string fileName)
    {
        // Arrange
        var (owner, courseId, lessonId) = await CreateOwnerWithLessonAsync();
        using var client = owner;

        // Act
        var response = await PutVideoAsync(client, courseId, lessonId, fileName, _mp4Bytes);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null(await FindVideoAsync(lessonId));
        Assert.False(Directory.Exists(SourceDirectory));
    }

    [Fact]
    public async Task Upload_Mp4NameButOtherContent_ReturnsBadRequestInvalidVideoFileAsync()
    {
        // Arrange
        var (owner, courseId, lessonId) = await CreateOwnerWithLessonAsync();
        using var client = owner;

        // Act
        var response = await PutVideoAsync(client, courseId, lessonId, "bai-1.mp4", "MZ này là file chạy được, không phải mp4"u8.ToArray());

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("INVALID_VIDEO_FILE", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString());
        Assert.Null(await FindVideoAsync(lessonId));
        Assert.False(Directory.Exists(SourceDirectory));
    }

    [Fact]
    public async Task Upload_DeclaredLengthOverOneGigabyte_ReturnsBadRequestOnContentLengthAsync()
    {
        // Arrange
        var (owner, courseId, lessonId) = await CreateOwnerWithLessonAsync();
        using var client = owner;
        using var content = new DeclaredLengthContent(1024L * 1024 * 1024 + 1);

        // Act
        var response = await client.PutAsync($"{VideoUrl(courseId, lessonId)}?fileName=lon.mp4", content);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.True(errors.TryGetProperty("contentLength", out _));
        Assert.Null(await FindVideoAsync(lessonId));
    }

    [Fact]
    public async Task Upload_AnonymousCaller_ReturnsUnauthorizedAsync()
    {
        // Arrange
        var (owner, courseId, lessonId) = await CreateOwnerWithLessonAsync();
        owner.Dispose();
        using var anonymous = Host.CreateClient();

        // Act
        var response = await PutVideoAsync(anonymous, courseId, lessonId, "bai-1.mp4", _mp4Bytes);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Upload_StudentRole_ReturnsForbiddenAsync()
    {
        // Arrange
        var (owner, courseId, lessonId) = await CreateOwnerWithLessonAsync();
        owner.Dispose();
        using var student = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Student));

        // Act
        var response = await PutVideoAsync(student, courseId, lessonId, "bai-1.mp4", _mp4Bytes);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Null(await FindVideoAsync(lessonId));
    }

    [Fact]
    public async Task Upload_InstructorOfOtherCourse_ReturnsForbiddenForPutAndGetAsync()
    {
        // Arrange
        var (owner, courseId, lessonId) = await CreateOwnerWithLessonAsync();
        owner.Dispose();
        var other = await CreateInstructorAsync();
        using var otherClient = await CreateAuthorizedClientAsync(other);

        // Act
        var put = await PutVideoAsync(otherClient, courseId, lessonId, "bai-1.mp4", _mp4Bytes);
        var get = await otherClient.GetAsync(VideoUrl(courseId, lessonId));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, put.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, get.StatusCode);
        Assert.Null(await FindVideoAsync(lessonId));
    }

    [Fact]
    public async Task Upload_LessonOfAnotherCourse_ReturnsNotFoundAsync()
    {
        // Arrange
        var (owner, courseId, _) = await CreateOwnerWithLessonAsync();
        using var client = owner;

        // Act
        var response = await PutVideoAsync(client, courseId, Guid.NewGuid(), "bai-1.mp4", _mp4Bytes);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteLesson_WithVideo_RemovesVideoRowAsync()
    {
        // Arrange
        var (owner, courseId, lessonId) = await CreateOwnerWithLessonAsync();
        using var client = owner;
        await PutVideoAsync(client, courseId, lessonId, "bai-1.mp4", _mp4Bytes);

        // Act
        var response = await client.DeleteAsync($"/api/v1/courses/{courseId}/lessons/{lessonId}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Null(await FindVideoAsync(lessonId));
    }

    private static string VideoUrl(Guid courseId, Guid lessonId) => $"/api/v1/courses/{courseId}/lessons/{lessonId}/video";

    private static async Task<HttpResponseMessage> PutVideoAsync(HttpClient client, Guid courseId, Guid lessonId, string fileName, byte[] bytes)
    {
        using var content = new ByteArrayContent(bytes);
        content.Headers.ContentType = new MediaTypeHeaderValue("video/mp4");
        return await client.PutAsync($"{VideoUrl(courseId, lessonId)}?fileName={Uri.EscapeDataString(fileName)}", content);
    }

    private async Task<(HttpClient Client, Guid CourseId, Guid LessonId)> CreateOwnerWithLessonAsync()
    {
        var instructor = await CreateInstructorAsync();
        var client = await CreateAuthorizedClientAsync(instructor);
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        var category = await admin.PostAsJsonAsync("/api/v1/categories", new { name = $"Lập trình {Guid.NewGuid():N}" });
        category.EnsureSuccessStatusCode();
        var categoryId = (await category.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("categoryId").GetGuid();
        var course = await client.PostAsJsonAsync("/api/v1/courses", new { categoryId, title = "Khóa mẫu", price = 100000 });
        course.EnsureSuccessStatusCode();
        var courseId = (await course.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("courseId").GetGuid();
        var lesson = await client.PostAsJsonAsync($"/api/v1/courses/{courseId}/lessons", new { lessonTitle = "Bài 1" });
        lesson.EnsureSuccessStatusCode();
        return (client, courseId, (await lesson.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("lessonId").GetGuid());
    }

    private async Task<Guid> CreateInstructorAsync()
    {
        var userId = await Host.CreateUserAsync(RoleNames.Student);
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        var response = await admin.PostAsync($"/api/v1/users/{userId}/instructor-approval", content: null);
        response.EnsureSuccessStatusCode();
        return userId;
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

    /// <summary>Nội dung chỉ khai báo độ dài lớn ở header; Handler từ chối trước khi đọc thân nên không cần gửi đủ byte.</summary>
    private sealed class DeclaredLengthContent(long length) : HttpContent
    {
        protected override Task SerializeToStreamAsync(Stream stream, System.Net.TransportContext? context) => Task.CompletedTask;

        protected override bool TryComputeLength(out long computed)
        {
            computed = length;
            return true;
        }
    }
}
