using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.DependencyInjection;
using TeduMarket.Api.Common;
using TeduMarket.Api.IntegrationTests.Common;
using TeduMarket.Api.IntegrationTests.Identity;
using TeduMarket.Domain.Course;
using TeduMarket.Domain.Identity;
using TeduMarket.Infrastructure.Persistence;
using CourseAggregate = TeduMarket.Domain.Course.Course;

namespace TeduMarket.Api.IntegrationTests.Course;

/// <summary>Luồng: Bản đã duyệt gần nhất và sửa khóa Đã đăng phải duyệt lại (T30, FR-22, FR-49).</summary>
[Trait("Category", "Integration")]
[Collection(PostgresTestGroup.Name)]
public sealed class CourseVersioningTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
{
    private IdentityTestHost? _host;

    private IdentityTestHost Host => _host!;

    public async Task InitializeAsync()
    {
        _host = new IdentityTestHost(await postgres.CreateDatabaseAsync());
        await _host.RegisterSampleClientAsync();
    }

    public async Task DisposeAsync()
    {
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }
    }

    public void Dispose() => _host?.Dispose();

    [Fact]
    public async Task Approve_PendingCourse_StoresSnapshotOfApprovedContentAsync()
    {
        // Arrange
        var (owner, courseId, categoryId) = await CreatePendingCourseAsync();
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        using var instructor = owner;

        // Act
        (await admin.PostAsync($"/api/v1/courses/{courseId}/approval", content: null)).EnsureSuccessStatusCode();

        // Assert
        var snapshot = (await FindVersionAsync(courseId))!.ReadSnapshot();
        Assert.Equal("Khóa mẫu", snapshot.Title);
        Assert.Equal(100000m, snapshot.Price);
        Assert.Equal(categoryId, snapshot.CategoryId);
        Assert.Equal(["Bài 1"], snapshot.Lessons.Select(lesson => lesson.LessonTitle));
    }

    [Fact]
    public async Task Update_InstructorOnPublishedCourse_ReturnsToPendingAndPublicVersionKeepsOldContentAsync()
    {
        // Arrange
        var (owner, courseId, categoryId) = await CreatePublishedCourseAsync();
        using var instructor = owner;

        // Act
        var response = await instructor.PutAsJsonAsync($"/api/v1/courses/{courseId}", new { categoryId, title = "Tiêu đề mới", price = 1 });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("PendingApproval", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());
        var stored = await FindCourseAsync(courseId);
        Assert.Equal(CourseStatus.PendingApproval, stored.Status);
        Assert.Equal("Tiêu đề mới", stored.Title);
        Assert.Equal("Khóa mẫu", (await FindVersionAsync(courseId))!.ReadSnapshot().Title);
    }

    [Fact]
    public async Task Approve_AfterInstructorEdit_ReplacesSnapshotWithNewContentAsync()
    {
        // Arrange
        var (owner, courseId, categoryId) = await CreatePublishedCourseAsync();
        using var instructor = owner;
        await instructor.PutAsJsonAsync($"/api/v1/courses/{courseId}", new { categoryId, title = "Tiêu đề mới", price = 1 });
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        (await admin.PostAsync($"/api/v1/courses/{courseId}/approval", content: null)).EnsureSuccessStatusCode();

        // Assert
        Assert.Equal(CourseStatus.Published, (await FindCourseAsync(courseId)).Status);
        Assert.Equal("Tiêu đề mới", (await FindVersionAsync(courseId))!.ReadSnapshot().Title);
        Assert.Equal(1, await CountVersionsAsync(courseId));
    }

    [Fact]
    public async Task Update_AdminOnPublishedCourse_StaysPublishedAndSnapshotFollowsAsync()
    {
        // Arrange
        var (owner, courseId, categoryId) = await CreatePublishedCourseAsync();
        owner.Dispose();
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var response = await admin.PutAsJsonAsync($"/api/v1/courses/{courseId}", new { categoryId, title = "Admin sửa", price = 5 });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(CourseStatus.Published, (await FindCourseAsync(courseId)).Status);
        var snapshot = (await FindVersionAsync(courseId))!.ReadSnapshot();
        Assert.Equal("Admin sửa", snapshot.Title);
        Assert.Equal(5m, snapshot.Price);
    }

    [Fact]
    public async Task AddLesson_InstructorOnPublishedCourse_ReturnsToPendingAndSnapshotKeepsLessonsAsync()
    {
        // Arrange
        var (owner, courseId, _) = await CreatePublishedCourseAsync();
        using var instructor = owner;

        // Act
        var response = await instructor.PostAsJsonAsync($"/api/v1/courses/{courseId}/lessons", new { lessonTitle = "Bài 2" });

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(CourseStatus.PendingApproval, (await FindCourseAsync(courseId)).Status);
        Assert.Equal(["Bài 1"], (await FindVersionAsync(courseId))!.ReadSnapshot().Lessons.Select(lesson => lesson.LessonTitle));
    }

    [Fact]
    public async Task AddLesson_AdminOnPublishedCourse_SnapshotIncludesNewLessonAsync()
    {
        // Arrange
        var (owner, courseId, _) = await CreatePublishedCourseAsync();
        owner.Dispose();
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        (await admin.PostAsJsonAsync($"/api/v1/courses/{courseId}/lessons", new { lessonTitle = "Bài 2" })).EnsureSuccessStatusCode();

        // Assert
        Assert.Equal(CourseStatus.Published, (await FindCourseAsync(courseId)).Status);
        Assert.Equal(["Bài 1", "Bài 2"], (await FindVersionAsync(courseId))!.ReadSnapshot().Lessons.Select(lesson => lesson.LessonTitle));
    }

    [Fact]
    public async Task Submit_AdminOnDraftCourse_CreatesSnapshotAsync()
    {
        // Arrange
        var (owner, courseId, _) = await CreateOwnerWithCourseAsync();
        await AddLessonAsync(owner, courseId);
        owner.Dispose();
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        (await admin.PostAsync($"/api/v1/courses/{courseId}/submission", content: null)).EnsureSuccessStatusCode();

        // Assert
        Assert.Equal("Khóa mẫu", (await FindVersionAsync(courseId))!.ReadSnapshot().Title);
    }

    [Fact]
    public async Task Update_InstructorOnDraftCourse_StaysDraftWithoutSnapshotAsync()
    {
        // Arrange
        var (owner, courseId, categoryId) = await CreateOwnerWithCourseAsync();
        using var instructor = owner;

        // Act
        (await instructor.PutAsJsonAsync($"/api/v1/courses/{courseId}", new { categoryId, title = "Đổi", price = 1 })).EnsureSuccessStatusCode();

        // Assert
        Assert.Equal(CourseStatus.Draft, (await FindCourseAsync(courseId)).Status);
        Assert.Null(await FindVersionAsync(courseId));
    }

    [Fact]
    public async Task Update_InstructorOfOtherCourse_ReturnsForbiddenAndKeepsPublishedAsync()
    {
        // Arrange
        var (owner, courseId, categoryId) = await CreatePublishedCourseAsync();
        owner.Dispose();
        using var attacker = await CreateAuthorizedClientAsync((await CreateInstructorAsync()).UserId);

        // Act
        var response = await attacker.PutAsJsonAsync($"/api/v1/courses/{courseId}", new { categoryId, title = "Chiếm", price = 1 });

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(CourseStatus.Published, (await FindCourseAsync(courseId)).Status);
    }

    [Fact]
    public async Task Approve_Course_EvictsCatalogOutputCacheAsync()
    {
        // Arrange
        var (owner, courseId, _) = await CreatePendingCourseAsync();
        owner.Dispose();
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        var cacheStore = Host.Services.GetRequiredService<IOutputCacheStore>();
        await cacheStore.SetAsync("catalog-entry", Encoding.UTF8.GetBytes("cũ"), [ApiPolicies.CatalogCacheTag], TimeSpan.FromMinutes(5), CancellationToken.None);

        // Act
        (await admin.PostAsync($"/api/v1/courses/{courseId}/approval", content: null)).EnsureSuccessStatusCode();

        // Assert
        Assert.Null(await cacheStore.GetAsync("catalog-entry", CancellationToken.None));
    }

    [Fact]
    public async Task Update_InstructorOnPublishedCourse_EvictsCatalogOutputCacheAsync()
    {
        // Arrange
        var (owner, courseId, categoryId) = await CreatePublishedCourseAsync();
        using var instructor = owner;
        var cacheStore = Host.Services.GetRequiredService<IOutputCacheStore>();
        await cacheStore.SetAsync("catalog-entry", Encoding.UTF8.GetBytes("cũ"), [ApiPolicies.CatalogCacheTag], TimeSpan.FromMinutes(5), CancellationToken.None);

        // Act
        (await instructor.PutAsJsonAsync($"/api/v1/courses/{courseId}", new { categoryId, title = "Mới", price = 1 })).EnsureSuccessStatusCode();

        // Assert
        Assert.Null(await cacheStore.GetAsync("catalog-entry", CancellationToken.None));
    }

    private async Task<(HttpClient Owner, Guid CourseId, Guid CategoryId)> CreatePendingCourseAsync()
    {
        var (client, courseId, categoryId) = await CreateOwnerWithCourseAsync();
        await AddLessonAsync(client, courseId);
        (await client.PostAsync($"/api/v1/courses/{courseId}/submission", content: null)).EnsureSuccessStatusCode();
        return (client, courseId, categoryId);
    }

    private async Task<(HttpClient Owner, Guid CourseId, Guid CategoryId)> CreatePublishedCourseAsync()
    {
        var (client, courseId, categoryId) = await CreatePendingCourseAsync();
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        (await admin.PostAsync($"/api/v1/courses/{courseId}/approval", content: null)).EnsureSuccessStatusCode();
        return (client, courseId, categoryId);
    }

    private async Task<(HttpClient Client, Guid CourseId, Guid CategoryId)> CreateOwnerWithCourseAsync()
    {
        var instructor = await CreateInstructorAsync();
        var client = await CreateAuthorizedClientAsync(instructor.UserId);
        var categoryId = await CreateCategoryAsync();
        var response = await client.PostAsJsonAsync("/api/v1/courses", new { categoryId, title = "Khóa mẫu", price = 100000 });
        response.EnsureSuccessStatusCode();
        return (client, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("courseId").GetGuid(), categoryId);
    }

    private static async Task AddLessonAsync(HttpClient client, Guid courseId) =>
        (await client.PostAsJsonAsync($"/api/v1/courses/{courseId}/lessons", new { lessonTitle = "Bài 1" })).EnsureSuccessStatusCode();

    private async Task<Guid> CreateCategoryAsync()
    {
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        var response = await admin.PostAsJsonAsync("/api/v1/categories", new { name = $"Lập trình {Guid.NewGuid():N}" });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("categoryId").GetGuid();
    }

    private async Task<(Guid UserId, Guid ProfileId)> CreateInstructorAsync()
    {
        var userId = await Host.CreateUserAsync(RoleNames.Student);
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        var response = await admin.PostAsync($"/api/v1/users/{userId}/instructor-approval", content: null);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return (userId, body.GetProperty("instructorProfileId").GetGuid());
    }

    private async Task<CourseAggregate> FindCourseAsync(Guid courseId)
    {
        await using var scope = Host.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return dbContext.Set<CourseAggregate>().Single(course => course.CourseId == courseId);
    }

    private async Task<LastApprovedVersion?> FindVersionAsync(Guid courseId)
    {
        await using var scope = Host.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return dbContext.Set<LastApprovedVersion>().SingleOrDefault(version => version.CourseId == courseId);
    }

    private async Task<int> CountVersionsAsync(Guid courseId)
    {
        await using var scope = Host.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return dbContext.Set<LastApprovedVersion>().Count(version => version.CourseId == courseId);
    }

    private async Task<HttpClient> CreateAuthorizedClientAsync(Guid userId)
    {
        var tokens = await Host.LoginAsync(userId);
        var client = Host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.GetProperty("access_token").GetString());
        return client;
    }
}
