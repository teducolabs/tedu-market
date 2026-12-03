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

namespace TeduMarket.Api.IntegrationTests.Video;

/// <summary>Luồng: Học viên có Enrollment gửi Báo lỗi video cho Bài học lỗi, Admin thấy trong danh sách kèm Bài học; người chưa mua bị từ chối (T57, FR-50).</summary>
[Trait("Category", "Integration")]
[Collection(PostgresTestGroup.Name)]
public sealed class VideoErrorReportTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
{
    private static readonly byte[] _mp4Bytes = [0, 0, 0, 0x20, (byte)'f', (byte)'t', (byte)'y', (byte)'p', (byte)'i', (byte)'s', (byte)'o', (byte)'m', 0, 0, 0, 0];

    private readonly string _videoRoot = Path.Combine(Path.GetTempPath(), $"tedu-error-report-{Guid.NewGuid():N}");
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
    public async Task Send_EnrolledStudentOnFailedVideo_AppearsInAdminListWithLessonAsync()
    {
        // Arrange
        var scenario = await CreateScenarioAsync("Failed");
        var studentId = await Host.CreateUserAsync(RoleNames.Student);
        await AddEnrollmentAsync(studentId, scenario.CourseId);
        using var student = await CreateClientAsync(studentId);
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var sent = await student.PostAsync(SendUrl(scenario), content: null);
        var list = await admin.GetAsync("/api/v1/video-error-reports");

        // Assert
        Assert.Equal(HttpStatusCode.OK, sent.StatusCode);
        var body = await list.Content.ReadFromJsonAsync<JsonElement>();
        var item = Assert.Single(body.GetProperty("items").EnumerateArray());
        Assert.Equal(1, body.GetProperty("totalCount").GetInt32());
        Assert.Equal(scenario.LessonId, item.GetProperty("lessonId").GetGuid());
        Assert.Equal("Bài lỗi", item.GetProperty("lessonTitle").GetString());
        Assert.Equal(scenario.CourseId, item.GetProperty("courseId").GetGuid());
        Assert.Equal(studentId, item.GetProperty("studentId").GetGuid());
        Assert.Equal("Failed", item.GetProperty("videoProcessingStatus").GetString());
    }

    [Fact]
    public async Task Send_StudentWithoutEnrollment_IsForbiddenAndListStaysEmptyAsync()
    {
        // Arrange
        var scenario = await CreateScenarioAsync("Failed");
        using var student = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Student));
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var sent = await student.PostAsync(SendUrl(scenario), content: null);
        var list = await admin.GetAsync("/api/v1/video-error-reports");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, sent.StatusCode);
        Assert.Equal(0, (await list.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Send_Twice_KeepsOneReportAndReturnsSameIdAsync()
    {
        // Arrange
        var scenario = await CreateScenarioAsync("Failed");
        var studentId = await Host.CreateUserAsync(RoleNames.Student);
        await AddEnrollmentAsync(studentId, scenario.CourseId);
        using var student = await CreateClientAsync(studentId);
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var first = await (await student.PostAsync(SendUrl(scenario), content: null)).Content.ReadFromJsonAsync<JsonElement>();
        var second = await (await student.PostAsync(SendUrl(scenario), content: null)).Content.ReadFromJsonAsync<JsonElement>();
        var list = await admin.GetAsync("/api/v1/video-error-reports");

        // Assert
        Assert.Equal(first.GetProperty("videoErrorReportId").GetGuid(), second.GetProperty("videoErrorReportId").GetGuid());
        Assert.Equal(1, (await list.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Send_VideoNotFailed_IsBadRequestAsync()
    {
        // Arrange
        var scenario = await CreateScenarioAsync("Ready");
        var studentId = await Host.CreateUserAsync(RoleNames.Student);
        await AddEnrollmentAsync(studentId, scenario.CourseId);
        using var student = await CreateClientAsync(studentId);

        // Act
        var sent = await student.PostAsync(SendUrl(scenario), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, sent.StatusCode);
        Assert.Contains("VIDEO_NOT_FAILED", await sent.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Send_Anonymous_IsUnauthorizedAndList_NonAdmin_IsForbiddenAsync()
    {
        // Arrange
        var scenario = await CreateScenarioAsync("Failed");
        using var anonymous = Host.CreateClient();
        using var student = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Student));

        // Act
        var sent = await anonymous.PostAsync(SendUrl(scenario), content: null);
        var anonymousList = await anonymous.GetAsync("/api/v1/video-error-reports");
        var studentList = await student.GetAsync("/api/v1/video-error-reports");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, sent.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousList.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, studentList.StatusCode);
    }

    private static string SendUrl(Scenario scenario) =>
        $"/api/v1/courses/{scenario.CourseId}/lessons/{scenario.LessonId}/video-error-reports";

    /// <summary>Khóa có một Bài học có Video đã tải lên, rồi đặt thẳng <c>VideoProcessingStatus</c> (ffmpeg không chạy trong test).</summary>
    private async Task<Scenario> CreateScenarioAsync(string videoStatus)
    {
        var instructorId = await Host.CreateUserAsync(RoleNames.Student);
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        (await admin.PostAsync($"/api/v1/users/{instructorId}/instructor-approval", content: null)).EnsureSuccessStatusCode();
        using var owner = await CreateClientAsync(instructorId);
        var category = await admin.PostAsJsonAsync("/api/v1/categories", new { name = $"Lập trình {Guid.NewGuid():N}" });
        var categoryId = (await category.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("categoryId").GetGuid();
        var course = await owner.PostAsJsonAsync("/api/v1/courses", new { categoryId, title = "Khóa báo lỗi", price = 100000 });
        var courseId = (await course.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("courseId").GetGuid();
        var lesson = await owner.PostAsJsonAsync($"/api/v1/courses/{courseId}/lessons", new { lessonTitle = "Bài lỗi" });
        var lessonId = (await lesson.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("lessonId").GetGuid();
        using var content = new ByteArrayContent(_mp4Bytes);
        (await owner.PutAsync($"/api/v1/courses/{courseId}/lessons/{lessonId}/video?fileName=bai.mp4", content)).EnsureSuccessStatusCode();
        await using var scope = Host.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlAsync($"UPDATE videos SET video_processing_status = {videoStatus} WHERE lesson_id = {lessonId}");
        return new Scenario(courseId, lessonId);
    }

    private async Task AddEnrollmentAsync(Guid studentId, Guid courseId)
    {
        await using var scope = Host.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        dbContext.Set<EnrollmentAggregate>().Add(EnrollmentAggregate.Create(studentId, courseId, _clock.GetUtcNow()));
        await dbContext.SaveChangesAsync();
    }

    private async Task<HttpClient> CreateClientAsync(Guid userId)
    {
        var tokens = await Host.LoginAsync(userId);
        var client = Host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.GetProperty("access_token").GetString());
        return client;
    }

    private sealed record Scenario(Guid CourseId, Guid LessonId);
}
