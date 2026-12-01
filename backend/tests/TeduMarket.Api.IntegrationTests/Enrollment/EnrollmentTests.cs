using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TeduMarket.Api.IntegrationTests.Common;
using TeduMarket.Api.IntegrationTests.Identity;
using TeduMarket.Application.Enrollment;
using TeduMarket.Domain.Identity;
using TeduMarket.Infrastructure.Persistence;
using EnrollmentAggregate = TeduMarket.Domain.Enrollment.Enrollment;

namespace TeduMarket.Api.IntegrationTests.Enrollment;

/// <summary>Luồng: Enrollment unique theo (Học viên, Khóa học), truy vấn sở hữu, Khóa học của tôi chỉ trả khóa của chính Học viên, khóa có Enrollment không xóa được (T41, FR-15, NFR-04).</summary>
[Trait("Category", "Integration")]
[Collection(PostgresTestGroup.Name)]
public sealed class EnrollmentTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
{
    private static readonly DateTimeOffset _now = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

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
    public async Task Add_SameStudentAndCourseTwice_IsRejectedByUniqueIndexAsync()
    {
        // Arrange
        var studentId = await Host.CreateUserAsync(RoleNames.Student);
        var course = await CreatePublishedCourseAsync("Khóa trùng");
        await AddEnrollmentAsync(studentId, course.CourseId);

        // Act
        async Task Act() => await AddEnrollmentAsync(studentId, course.CourseId);

        // Assert
        var exception = await Assert.ThrowsAsync<DbUpdateException>(Act);
        Assert.Contains("ux_enrollments_student_id_course_id", exception.InnerException!.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Add_SameCourseForTwoStudents_BothSucceedAsync()
    {
        // Arrange
        var course = await CreatePublishedCourseAsync("Khóa chung");
        var first = await Host.CreateUserAsync(RoleNames.Student);
        var second = await Host.CreateUserAsync(RoleNames.Student);

        // Act
        await AddEnrollmentAsync(first, course.CourseId);
        await AddEnrollmentAsync(second, course.CourseId);

        // Assert
        var reader = await ReadAsync(reader => reader.ExistsAsync(second, course.CourseId, CancellationToken.None));
        Assert.True(reader);
    }

    [Fact]
    public async Task Exists_OnlyForOwnedCourse_ReturnsTrueForOwnerAndFalseOtherwiseAsync()
    {
        // Arrange
        var owner = await Host.CreateUserAsync(RoleNames.Student);
        var stranger = await Host.CreateUserAsync(RoleNames.Student);
        var owned = await CreatePublishedCourseAsync("Đã mua");
        var other = await CreatePublishedCourseAsync("Chưa mua");
        await AddEnrollmentAsync(owner, owned.CourseId);

        // Act
        var ownerOwnsOwned = await ReadAsync(reader => reader.ExistsAsync(owner, owned.CourseId, CancellationToken.None));
        var ownerOwnsOther = await ReadAsync(reader => reader.ExistsAsync(owner, other.CourseId, CancellationToken.None));
        var strangerOwnsOwned = await ReadAsync(reader => reader.ExistsAsync(stranger, owned.CourseId, CancellationToken.None));

        // Assert
        Assert.True(ownerOwnsOwned);
        Assert.False(ownerOwnsOther);
        Assert.False(strangerOwnsOwned);
    }

    [Fact]
    public async Task MyCourses_StudentWithEnrollments_ReturnsOnlyOwnCoursesNewestFirstAsync()
    {
        // Arrange
        var me = await Host.CreateUserAsync(RoleNames.Student);
        var other = await Host.CreateUserAsync(RoleNames.Student);
        var older = await CreatePublishedCourseAsync("Mua trước");
        var newer = await CreatePublishedCourseAsync("Mua sau");
        var notMine = await CreatePublishedCourseAsync("Của người khác");
        await AddEnrollmentAsync(me, older.CourseId, _now);
        await AddEnrollmentAsync(me, newer.CourseId, _now.AddDays(1));
        await AddEnrollmentAsync(other, notMine.CourseId, _now.AddDays(2));
        using var client = await CreateAuthorizedClientAsync(me);

        // Act
        var response = await client.GetAsync("/api/v1/my-courses");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var items = (await response.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToList();
        Assert.Equal([newer.CourseId, older.CourseId], items.Select(item => item.GetProperty("courseId").GetGuid()).ToList());
        Assert.Equal("Mua sau", items[0].GetProperty("title").GetString());
        Assert.Equal(newer.Slug, items[0].GetProperty("slug").GetString());
        Assert.Equal(JsonValueKind.Null, items[0].GetProperty("thumbnailUrl").ValueKind);
        Assert.Equal(_now.AddDays(1), items[0].GetProperty("enrolledAt").GetDateTimeOffset());
    }

    [Fact]
    public async Task MyCourses_StudentWithoutEnrollment_ReturnsEmptyListAsync()
    {
        // Arrange
        using var client = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Student));

        // Act
        var response = await client.GetAsync("/api/v1/my-courses");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty((await response.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray());
    }

    [Fact]
    public async Task MyCourses_CourseEditedByInstructorAfterPurchase_StillShowsLastApprovedTitleAsync()
    {
        // Arrange
        var me = await Host.CreateUserAsync(RoleNames.Student);
        var course = await CreatePublishedCourseAsync("Bản đã duyệt");
        await AddEnrollmentAsync(me, course.CourseId);
        (await course.Owner.PutAsJsonAsync($"/api/v1/courses/{course.CourseId}", new { categoryId = course.CategoryId, title = "Bản chờ duyệt lại", price = 100 }))
            .EnsureSuccessStatusCode();
        using var client = await CreateAuthorizedClientAsync(me);

        // Act
        var items = await client.GetFromJsonAsync<JsonElement>("/api/v1/my-courses");

        // Assert
        Assert.Equal("Bản đã duyệt", Assert.Single(items.EnumerateArray()).GetProperty("title").GetString());
    }

    [Fact]
    public async Task MyCourses_NoTokenOrNotStudent_ReturnsUnauthorizedOrForbiddenAsync()
    {
        // Arrange
        using var guest = Host.CreateClient();
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var asGuest = await guest.GetAsync("/api/v1/my-courses");
        var asAdmin = await admin.GetAsync("/api/v1/my-courses");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, asGuest.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, asAdmin.StatusCode);
    }

    [Fact]
    public async Task DeleteCourse_CourseHasEnrollment_ReturnsBadRequestAndKeepsCourseAsync()
    {
        // Arrange
        var course = await CreatePublishedCourseAsync("Đã có người mua");
        await AddEnrollmentAsync(await Host.CreateUserAsync(RoleNames.Student), course.CourseId);

        // Act
        var response = await course.Owner.DeleteAsync($"/api/v1/courses/{course.CourseId}");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("COURSE_HAS_ENROLLMENT", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString());
        Assert.Equal(HttpStatusCode.OK, (await course.Owner.GetAsync($"/api/v1/courses/{course.CourseId}")).StatusCode);
    }

    private async Task AddEnrollmentAsync(Guid studentId, Guid courseId, DateTimeOffset? enrolledAt = null)
    {
        await using var scope = Host.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        dbContext.Set<EnrollmentAggregate>().Add(EnrollmentAggregate.Create(studentId, courseId, enrolledAt ?? _now));
        await dbContext.SaveChangesAsync();
    }

    private async Task<T> ReadAsync<T>(Func<IEnrollmentReader, Task<T>> read)
    {
        await using var scope = Host.Services.CreateAsyncScope();
        return await read(scope.ServiceProvider.GetRequiredService<IEnrollmentReader>());
    }

    private async Task<CourseFixture> CreatePublishedCourseAsync(string title)
    {
        var userId = await Host.CreateUserAsync(RoleNames.Student);
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        (await admin.PostAsync($"/api/v1/users/{userId}/instructor-approval", content: null)).EnsureSuccessStatusCode();
        var owner = await CreateAuthorizedClientAsync(userId);
        var categoryResponse = await admin.PostAsJsonAsync("/api/v1/categories", new { name = $"Lập trình {Guid.NewGuid():N}" });
        var categoryId = (await categoryResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("categoryId").GetGuid();
        var created = await (await owner.PostAsJsonAsync("/api/v1/courses", new { categoryId, title, price = 100 })).Content.ReadFromJsonAsync<JsonElement>();
        var courseId = created.GetProperty("courseId").GetGuid();
        (await owner.PostAsJsonAsync($"/api/v1/courses/{courseId}/lessons", new { lessonTitle = "Bài 1" })).EnsureSuccessStatusCode();
        (await owner.PostAsync($"/api/v1/courses/{courseId}/submission", content: null)).EnsureSuccessStatusCode();
        (await admin.PostAsync($"/api/v1/courses/{courseId}/approval", content: null)).EnsureSuccessStatusCode();
        return new CourseFixture(owner, courseId, categoryId, created.GetProperty("slug").GetString()!);
    }

    private async Task<HttpClient> CreateAuthorizedClientAsync(Guid userId)
    {
        var tokens = await Host.LoginAsync(userId);
        var client = Host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.GetProperty("access_token").GetString());
        return client;
    }

    private sealed record CourseFixture(HttpClient Owner, Guid CourseId, Guid CategoryId, string Slug);
}
