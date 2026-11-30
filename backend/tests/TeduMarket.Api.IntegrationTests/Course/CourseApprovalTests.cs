using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using TeduMarket.Api.IntegrationTests.Common;
using TeduMarket.Api.IntegrationTests.Identity;
using TeduMarket.Domain.Course;
using TeduMarket.Domain.Identity;
using TeduMarket.Infrastructure.Persistence;
using CourseAggregate = TeduMarket.Domain.Course.Course;

namespace TeduMarket.Api.IntegrationTests.Course;

/// <summary>Luồng: Gửi duyệt, Gửi lại, Duyệt, Từ chối kèm Lý do từ chối, Admin đăng không cần duyệt (T29, FR-21, FR-36, FR-49, FR-51).</summary>
[Trait("Category", "Integration")]
[Collection(PostgresTestGroup.Name)]
public sealed class CourseApprovalTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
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
    public async Task Submit_CourseWithoutLesson_ReturnsBadRequestAndStaysDraftAsync()
    {
        // Arrange
        var (client, courseId) = await CreateOwnerWithCourseAsync();
        using var owner = client;

        // Act
        var response = await owner.PostAsync($"/api/v1/courses/{courseId}/submission", content: null);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("COURSE_HAS_NO_LESSON", body.GetProperty("errorCode").GetString());
        Assert.Equal(CourseStatus.Draft, (await FindCourseAsync(courseId)).Status);
    }

    [Fact]
    public async Task Submit_CourseWithLesson_MovesToPendingApprovalAsync()
    {
        // Arrange
        var (client, courseId) = await CreateOwnerWithCourseAsync();
        using var owner = client;
        await AddLessonAsync(owner, courseId);

        // Act
        var response = await owner.PostAsync($"/api/v1/courses/{courseId}/submission", content: null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("PendingApproval", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());
        Assert.Equal(CourseStatus.PendingApproval, (await FindCourseAsync(courseId)).Status);
    }

    [Fact]
    public async Task Submit_AdminOnInstructorCourse_PublishesWithoutApprovalAsync()
    {
        // Arrange
        var (owner, courseId) = await CreateOwnerWithCourseAsync();
        await AddLessonAsync(owner, courseId);
        owner.Dispose();
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var response = await admin.PostAsync($"/api/v1/courses/{courseId}/submission", content: null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(CourseStatus.Published, (await FindCourseAsync(courseId)).Status);
    }

    [Fact]
    public async Task Submit_InstructorOfOtherCourse_ReturnsForbiddenAndKeepsDraftAsync()
    {
        // Arrange
        var (owner, courseId) = await CreateOwnerWithCourseAsync();
        await AddLessonAsync(owner, courseId);
        owner.Dispose();
        using var attacker = await CreateAuthorizedClientAsync((await CreateInstructorAsync()).UserId);

        // Act
        var response = await attacker.PostAsync($"/api/v1/courses/{courseId}/submission", content: null);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(CourseStatus.Draft, (await FindCourseAsync(courseId)).Status);
    }

    [Fact]
    public async Task Approve_AdminOnPendingCourse_PublishesAsync()
    {
        // Arrange
        var courseId = await CreatePendingCourseAsync();
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var response = await admin.PostAsync($"/api/v1/courses/{courseId}/approval", content: null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(CourseStatus.Published, (await FindCourseAsync(courseId)).Status);
    }

    [Fact]
    public async Task Approve_InstructorOwner_ReturnsForbiddenAndStaysPendingAsync()
    {
        // Arrange
        var (client, courseId) = await CreateOwnerWithCourseAsync();
        using var owner = client;
        await AddLessonAsync(owner, courseId);
        await owner.PostAsync($"/api/v1/courses/{courseId}/submission", content: null);

        // Act
        var response = await owner.PostAsync($"/api/v1/courses/{courseId}/approval", content: null);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(CourseStatus.PendingApproval, (await FindCourseAsync(courseId)).Status);
    }

    [Fact]
    public async Task Reject_WithoutReason_ReturnsFieldErrorAndStaysPendingAsync()
    {
        // Arrange
        var courseId = await CreatePendingCourseAsync();
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var response = await admin.PostAsJsonAsync($"/api/v1/courses/{courseId}/rejection", new { rejectionReason = " " });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.True(errors.TryGetProperty("rejectionReason", out _));
        Assert.Equal(CourseStatus.PendingApproval, (await FindCourseAsync(courseId)).Status);
        Assert.Equal(0, await CountRejectionsAsync(courseId));
    }

    [Fact]
    public async Task Reject_TwiceWithResubmitBetween_KeepsBothRejectionsNewestFirstAsync()
    {
        // Arrange
        var (client, courseId) = await CreateOwnerWithCourseAsync();
        using var owner = client;
        await AddLessonAsync(owner, courseId);
        await owner.PostAsync($"/api/v1/courses/{courseId}/submission", content: null);
        var adminId = await Host.CreateUserAsync(RoleNames.Admin);
        using var admin = await CreateAuthorizedClientAsync(adminId);

        // Act
        await admin.PostAsJsonAsync($"/api/v1/courses/{courseId}/rejection", new { rejectionReason = "Lần một" });
        await owner.PostAsync($"/api/v1/courses/{courseId}/resubmission", content: null);
        await admin.PostAsJsonAsync($"/api/v1/courses/{courseId}/rejection", new { rejectionReason = "Lần hai" });
        var response = await owner.GetAsync($"/api/v1/courses/{courseId}/rejections");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var list = (await response.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToList();
        Assert.Equal(["Lần hai", "Lần một"], list.Select(item => item.GetProperty("rejectionReason").GetString()));
        Assert.All(list, item => Assert.Equal(adminId, item.GetProperty("rejectedByUserId").GetGuid()));
        Assert.Equal("Lần hai", (await FindCourseAsync(courseId)).RejectionReason);
    }

    [Fact]
    public async Task Rejections_InstructorOfOtherCourse_ReturnsForbiddenAsync()
    {
        // Arrange
        var (owner, courseId) = await CreateOwnerWithCourseAsync();
        owner.Dispose();
        using var attacker = await CreateAuthorizedClientAsync((await CreateInstructorAsync()).UserId);

        // Act
        var response = await attacker.GetAsync($"/api/v1/courses/{courseId}/rejections");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Reject_ThenResubmit_InstructorSeesReasonThenCourseIsPendingAgainAsync()
    {
        // Arrange
        var (client, courseId) = await CreateOwnerWithCourseAsync();
        using var owner = client;
        await AddLessonAsync(owner, courseId);
        await owner.PostAsync($"/api/v1/courses/{courseId}/submission", content: null);
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var rejected = await admin.PostAsJsonAsync($"/api/v1/courses/{courseId}/rejection", new { rejectionReason = "  Thiếu nội dung  " });
        var storedAfterReject = await FindCourseAsync(courseId);
        var resubmitted = await owner.PostAsync($"/api/v1/courses/{courseId}/resubmission", content: null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);
        var rejectedBody = await rejected.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Rejected", rejectedBody.GetProperty("status").GetString());
        Assert.Equal("Thiếu nội dung", rejectedBody.GetProperty("rejectionReason").GetString());
        Assert.Equal("Thiếu nội dung", storedAfterReject.RejectionReason);
        Assert.Equal(HttpStatusCode.OK, resubmitted.StatusCode);
        var stored = await FindCourseAsync(courseId);
        Assert.Equal(CourseStatus.PendingApproval, stored.Status);
        Assert.Null(stored.RejectionReason);
    }

    [Fact]
    public async Task Resubmit_DraftCourse_ReturnsBadRequestAsync()
    {
        // Arrange
        var (client, courseId) = await CreateOwnerWithCourseAsync();
        using var owner = client;
        await AddLessonAsync(owner, courseId);

        // Act
        var response = await owner.PostAsync($"/api/v1/courses/{courseId}/resubmission", content: null);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("INVALID_COURSE_STATUS", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString());
        Assert.Equal(CourseStatus.Draft, (await FindCourseAsync(courseId)).Status);
    }

    [Fact]
    public async Task Approve_NoToken_ReturnsUnauthorizedAsync()
    {
        // Arrange
        using var anonymous = Host.CreateClient();

        // Act
        var response = await anonymous.PostAsync($"/api/v1/courses/{Guid.NewGuid()}/approval", content: null);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<Guid> CreatePendingCourseAsync()
    {
        var (client, courseId) = await CreateOwnerWithCourseAsync();
        using (client)
        {
            await AddLessonAsync(client, courseId);
            (await client.PostAsync($"/api/v1/courses/{courseId}/submission", content: null)).EnsureSuccessStatusCode();
        }

        return courseId;
    }

    private async Task<(HttpClient Client, Guid CourseId)> CreateOwnerWithCourseAsync()
    {
        var instructor = await CreateInstructorAsync();
        var client = await CreateAuthorizedClientAsync(instructor.UserId);
        var categoryId = await CreateCategoryAsync();
        var response = await client.PostAsJsonAsync("/api/v1/courses", new { categoryId, title = "Khóa mẫu", price = 100000 });
        response.EnsureSuccessStatusCode();
        return (client, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("courseId").GetGuid());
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

    private async Task<int> CountRejectionsAsync(Guid courseId)
    {
        await using var scope = Host.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return dbContext.Set<CourseRejection>().Count(rejection => rejection.CourseId == courseId);
    }

    private async Task<CourseAggregate> FindCourseAsync(Guid courseId)
    {
        await using var scope = Host.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return dbContext.Set<CourseAggregate>().Single(course => course.CourseId == courseId);
    }

    private async Task<HttpClient> CreateAuthorizedClientAsync(Guid userId)
    {
        var tokens = await Host.LoginAsync(userId);
        var client = Host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.GetProperty("access_token").GetString());
        return client;
    }
}
