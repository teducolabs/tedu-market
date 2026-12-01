using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TeduMarket.Api.IntegrationTests.Common;
using TeduMarket.Api.IntegrationTests.Identity;
using TeduMarket.Domain.Identity;
using TeduMarket.Infrastructure.Persistence;
using CouponAggregate = TeduMarket.Domain.Coupon.Coupon;

namespace TeduMarket.Api.IntegrationTests.Coupon;

/// <summary>Luồng: Admin tạo, xem, sửa, xóa Coupon; chỉ Admin được thao tác (T42, FR-31).</summary>
[Trait("Category", "Integration")]
[Collection(PostgresTestGroup.Name)]
public sealed class CouponTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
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
    public async Task Create_AllCourses_ReturnsCreatedWithNormalizedCodeAndListShowsItAsync()
    {
        // Arrange
        using var admin = await CreateClientAsync(RoleNames.Admin);
        var expiresAt = DateTimeOffset.UtcNow.AddDays(10);

        // Act
        var response = await admin.PostAsJsonAsync(
            "/api/v1/coupons", new { code = " tet-2027 ", discountPercent = 20, expiresAt, appliesToAllCourses = true });

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("TET-2027", created.GetProperty("code").GetString());
        Assert.Equal(20, created.GetProperty("discountPercent").GetInt32());
        Assert.True(created.GetProperty("appliesToAllCourses").GetBoolean());
        Assert.Empty(created.GetProperty("courses").EnumerateArray());
        var list = await admin.GetFromJsonAsync<JsonElement[]>("/api/v1/coupons");
        Assert.Equal([created.GetProperty("couponId").GetGuid()], list!.Select(item => item.GetProperty("couponId").GetGuid()));
    }

    [Fact]
    public async Task Create_LimitedCourses_ReturnsCoursesWithTitlesAsync()
    {
        // Arrange
        using var admin = await CreateClientAsync(RoleNames.Admin);
        var courseId = await CreateCourseAsync(admin, "Khóa giới hạn");

        // Act
        var response = await admin.PostAsJsonAsync(
            "/api/v1/coupons",
            new { code = "ONLY", discountPercent = 50, expiresAt = DateTimeOffset.UtcNow.AddDays(1), appliesToAllCourses = false, courseIds = new[] { courseId } });

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        var course = Assert.Single(created.GetProperty("courses").EnumerateArray());
        Assert.Equal(courseId, course.GetProperty("courseId").GetGuid());
        Assert.Equal("Khóa giới hạn", course.GetProperty("title").GetString());
    }

    [Fact]
    public async Task List_ManyCoupons_ReturnsNewestFirstAsync()
    {
        // Arrange
        using var admin = await CreateClientAsync(RoleNames.Admin);
        await CreateCouponAsync(admin, "FIRST");
        await CreateCouponAsync(admin, "SECOND");

        // Act
        var list = await admin.GetFromJsonAsync<JsonElement[]>("/api/v1/coupons");

        // Assert
        Assert.Equal(["SECOND", "FIRST"], list!.Select(item => item.GetProperty("code").GetString()));
    }

    [Fact]
    public async Task Update_Admin_ChangesFieldsAndReplacesCoursesAsync()
    {
        // Arrange
        using var admin = await CreateClientAsync(RoleNames.Admin);
        var oldCourseId = await CreateCourseAsync(admin, "Khóa cũ");
        var newCourseId = await CreateCourseAsync(admin, "Khóa mới");
        var couponId = await CreateCouponAsync(admin, "OLD", courseIds: [oldCourseId]);
        var pastExpiry = DateTimeOffset.UtcNow.AddDays(-1);

        // Act
        var response = await admin.PutAsJsonAsync(
            $"/api/v1/coupons/{couponId}",
            new { code = "NEW", discountPercent = 35, expiresAt = pastExpiry, appliesToAllCourses = false, courseIds = new[] { newCourseId } });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("NEW", updated.GetProperty("code").GetString());
        Assert.Equal(35, updated.GetProperty("discountPercent").GetInt32());
        Assert.Equal([newCourseId], updated.GetProperty("courses").EnumerateArray().Select(item => item.GetProperty("courseId").GetGuid()));
    }

    [Fact]
    public async Task Update_KeepingOwnCode_SucceedsAsync()
    {
        // Arrange
        using var admin = await CreateClientAsync(RoleNames.Admin);
        var couponId = await CreateCouponAsync(admin, "KEEP");

        // Act
        var response = await admin.PutAsJsonAsync(
            $"/api/v1/coupons/{couponId}",
            new { code = "keep", discountPercent = 5, expiresAt = DateTimeOffset.UtcNow.AddDays(2), appliesToAllCourses = true });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Delete_Admin_ReturnsNoContentAndRemovesCouponWithItsCoursesAsync()
    {
        // Arrange
        using var admin = await CreateClientAsync(RoleNames.Admin);
        var courseId = await CreateCourseAsync(admin, "Khóa");
        var couponId = await CreateCouponAsync(admin, "BYE", courseIds: [courseId]);

        // Act
        var response = await admin.DeleteAsync($"/api/v1/coupons/{couponId}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty((await admin.GetFromJsonAsync<JsonElement[]>("/api/v1/coupons"))!);
        Assert.Equal(0, await CountCouponCoursesAsync());
    }

    [Fact]
    public async Task DeleteCourse_CourseInCoupon_RemovesLimitRowAndKeepsCouponAsync()
    {
        // Arrange
        using var admin = await CreateClientAsync(RoleNames.Admin);
        var courseId = await CreateCourseAsync(admin, "Khóa sắp xóa");
        await CreateCouponAsync(admin, "LIMIT", courseIds: [courseId]);

        // Act
        var response = await admin.DeleteAsync($"/api/v1/courses/{courseId}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var coupon = Assert.Single((await admin.GetFromJsonAsync<JsonElement[]>("/api/v1/coupons"))!);
        Assert.False(coupon.GetProperty("appliesToAllCourses").GetBoolean());
        Assert.Empty(coupon.GetProperty("courses").EnumerateArray());
    }

    [Fact]
    public async Task Create_DuplicateCodeIgnoringCase_ReturnsFieldErrorOnCodeAsync()
    {
        // Arrange
        using var admin = await CreateClientAsync(RoleNames.Admin);
        await CreateCouponAsync(admin, "Sale");

        // Act
        var response = await admin.PostAsJsonAsync(
            "/api/v1/coupons", new { code = "SALE", discountPercent = 10, expiresAt = DateTimeOffset.UtcNow.AddDays(1), appliesToAllCourses = true });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty("code", out _));
        Assert.Single((await admin.GetFromJsonAsync<JsonElement[]>("/api/v1/coupons"))!);
    }

    [Fact]
    public async Task Create_InvalidFields_ReturnsFieldErrorsAsync()
    {
        // Arrange
        using var admin = await CreateClientAsync(RoleNames.Admin);

        // Act
        var response = await admin.PostAsJsonAsync(
            "/api/v1/coupons", new { code = "a", discountPercent = 101, appliesToAllCourses = false });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.True(errors.TryGetProperty("code", out _));
        Assert.True(errors.TryGetProperty("discountPercent", out _));
        Assert.True(errors.TryGetProperty("expiresAt", out _));
        Assert.True(errors.TryGetProperty("courseIds", out _));
    }

    [Fact]
    public async Task Create_ExpiresAtInPast_ReturnsFieldErrorOnExpiresAtAsync()
    {
        // Arrange
        using var admin = await CreateClientAsync(RoleNames.Admin);

        // Act
        var response = await admin.PostAsJsonAsync(
            "/api/v1/coupons", new { code = "OLD", discountPercent = 10, expiresAt = DateTimeOffset.UtcNow.AddMinutes(-1), appliesToAllCourses = true });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty("expiresAt", out _));
    }

    [Fact]
    public async Task Create_UnknownCourse_ReturnsFieldErrorOnCourseIdsAsync()
    {
        // Arrange
        using var admin = await CreateClientAsync(RoleNames.Admin);

        // Act
        var response = await admin.PostAsJsonAsync(
            "/api/v1/coupons",
            new { code = "GHOST", discountPercent = 10, expiresAt = DateTimeOffset.UtcNow.AddDays(1), appliesToAllCourses = false, courseIds = new[] { Guid.NewGuid() } });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty("courseIds", out _));
    }

    [Fact]
    public async Task Update_UnknownCoupon_ReturnsNotFoundAsync()
    {
        // Arrange
        using var admin = await CreateClientAsync(RoleNames.Admin);

        // Act
        var response = await admin.PutAsJsonAsync(
            $"/api/v1/coupons/{Guid.NewGuid()}",
            new { code = "ABC", discountPercent = 10, expiresAt = DateTimeOffset.UtcNow.AddDays(1), appliesToAllCourses = true });

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_UnknownCoupon_ReturnsNotFoundAsync()
    {
        // Arrange
        using var admin = await CreateClientAsync(RoleNames.Admin);

        // Act
        var response = await admin.DeleteAsync($"/api/v1/coupons/{Guid.NewGuid()}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData(RoleNames.Instructor)]
    [InlineData(RoleNames.Student)]
    public async Task Access_NotAdmin_ReturnsForbiddenAndKeepsCouponAsync(string role)
    {
        // Arrange
        using var admin = await CreateClientAsync(RoleNames.Admin);
        var couponId = await CreateCouponAsync(admin, "KEEP");
        using var client = await CreateClientAsync(role);
        var body = new { code = "OTHER", discountPercent = 10, expiresAt = DateTimeOffset.UtcNow.AddDays(1), appliesToAllCourses = true };

        // Act
        var list = await client.GetAsync("/api/v1/coupons");
        var create = await client.PostAsJsonAsync("/api/v1/coupons", body);
        var update = await client.PutAsJsonAsync($"/api/v1/coupons/{couponId}", body);
        var delete = await client.DeleteAsync($"/api/v1/coupons/{couponId}");

        // Assert
        Assert.Equal(
            [HttpStatusCode.Forbidden, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden],
            [list.StatusCode, create.StatusCode, update.StatusCode, delete.StatusCode]);
        var coupon = Assert.Single((await admin.GetFromJsonAsync<JsonElement[]>("/api/v1/coupons"))!);
        Assert.Equal("KEEP", coupon.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Access_NoToken_ReturnsUnauthorizedAsync()
    {
        // Arrange
        using var client = Host.CreateClient();
        var id = Guid.NewGuid();
        var body = new { code = "ABC", discountPercent = 10, expiresAt = DateTimeOffset.UtcNow.AddDays(1), appliesToAllCourses = true };

        // Act
        var list = await client.GetAsync("/api/v1/coupons");
        var create = await client.PostAsJsonAsync("/api/v1/coupons", body);
        var update = await client.PutAsJsonAsync($"/api/v1/coupons/{id}", body);
        var delete = await client.DeleteAsync($"/api/v1/coupons/{id}");

        // Assert
        Assert.Equal(
            [HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized],
            [list.StatusCode, create.StatusCode, update.StatusCode, delete.StatusCode]);
    }

    private static async Task<Guid> CreateCouponAsync(HttpClient admin, string code, IReadOnlyList<Guid>? courseIds = null)
    {
        var response = await admin.PostAsJsonAsync(
            "/api/v1/coupons",
            new
            {
                code,
                discountPercent = 10,
                expiresAt = DateTimeOffset.UtcNow.AddDays(5),
                appliesToAllCourses = courseIds is null,
                courseIds,
            });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("couponId").GetGuid();
    }

    private async Task<Guid> CreateCourseAsync(HttpClient admin, string title)
    {
        var category = await admin.PostAsJsonAsync("/api/v1/categories", new { name = $"Nhóm {Guid.NewGuid():N}" });
        category.EnsureSuccessStatusCode();
        var categoryId = (await category.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("categoryId").GetGuid();
        var instructorUserId = await Host.CreateUserAsync(RoleNames.Student);
        var approval = await admin.PostAsync($"/api/v1/users/{instructorUserId}/instructor-approval", content: null);
        approval.EnsureSuccessStatusCode();
        var instructorProfileId = (await approval.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("instructorProfileId").GetGuid();
        var response = await admin.PostAsJsonAsync("/api/v1/courses", new { instructorProfileId, categoryId, title, price = 100000 });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("courseId").GetGuid();
    }

    private async Task<int> CountCouponCoursesAsync()
    {
        await using var scope = Host.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await dbContext.Set<CouponAggregate>().SelectMany(coupon => coupon.Courses).CountAsync();
    }

    private async Task<HttpClient> CreateClientAsync(string role)
    {
        var tokens = await Host.LoginAsync(await Host.CreateUserAsync(role));
        var client = Host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.GetProperty("access_token").GetString());
        return client;
    }
}
