using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using TeduMarket.Api.IntegrationTests.Common;
using TeduMarket.Api.IntegrationTests.Identity;
using TeduMarket.Domain.Identity;
using TeduMarket.Infrastructure.Persistence;
using EnrollmentAggregate = TeduMarket.Domain.Enrollment.Enrollment;

namespace TeduMarket.Api.IntegrationTests.Cart;

/// <summary>Luồng: Học viên thêm, xóa khóa, áp Coupon ở Giỏ hàng; khóa đã mua bị từ chối; giỏ chỉ của chính Học viên (T43, FR-06, FR-07, FR-29, FR-30).</summary>
[Trait("Category", "Integration")]
[Collection(PostgresTestGroup.Name)]
public sealed class CartTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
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
    public async Task AddCourse_PublishedCourse_ReturnsCartWithPriceAndGetShowsItAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 150_000, publish: true);
        using var student = await CreateStudentClientAsync();

        // Act
        var response = await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId = course.CourseId });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cart = await response.Content.ReadFromJsonAsync<JsonElement>();
        var item = Assert.Single(cart.GetProperty("items").EnumerateArray());
        Assert.Equal(course.CourseId, item.GetProperty("courseId").GetGuid());
        Assert.Equal("Khóa A", item.GetProperty("title").GetString());
        Assert.Equal(150_000m, item.GetProperty("price").GetDecimal());
        Assert.Equal(150_000m, cart.GetProperty("finalPrice").GetDecimal());
        var fetched = await student.GetFromJsonAsync<JsonElement>("/api/v1/cart");
        Assert.Equal(course.CourseId, Assert.Single(fetched.GetProperty("items").EnumerateArray()).GetProperty("courseId").GetGuid());
    }

    [Fact]
    public async Task AddCourse_SameCourseTwice_KeepsSingleItemAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 100_000, publish: true);
        using var student = await CreateStudentClientAsync();
        (await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId = course.CourseId })).EnsureSuccessStatusCode();

        // Act
        var response = await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId = course.CourseId });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cart = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Single(cart.GetProperty("items").EnumerateArray());
        Assert.Equal(100_000m, cart.GetProperty("finalPrice").GetDecimal());
    }

    [Fact]
    public async Task AddCourse_CourseAlreadyOwned_ReturnsBadRequestAndLeavesCartEmptyAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Đã mua", 100_000, publish: true);
        var studentId = await Host.CreateUserAsync(RoleNames.Student);
        await AddEnrollmentAsync(studentId, course.CourseId);
        using var student = await CreateClientAsync(studentId);

        // Act
        var response = await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId = course.CourseId });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("COURSE_ALREADY_OWNED", problem.GetProperty("errorCode").GetString());
        Assert.Empty((await student.GetFromJsonAsync<JsonElement>("/api/v1/cart")).GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task AddCourse_CourseNotPublishedOrMissing_ReturnsNotFoundAsync()
    {
        // Arrange
        var draft = await CreateCourseAsync("Chưa đăng", 100_000, publish: false);
        using var student = await CreateStudentClientAsync();

        // Act
        var draftResponse = await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId = draft.CourseId });
        var missingResponse = await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId = Guid.NewGuid() });

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, draftResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingResponse.StatusCode);
    }

    [Fact]
    public async Task AddCourse_EmptyCourseId_ReturnsBadRequestOnCourseIdAsync()
    {
        // Arrange
        using var student = await CreateStudentClientAsync();

        // Act
        var response = await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId = Guid.Empty });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.True(errors.TryGetProperty("courseId", out _));
    }

    [Fact]
    public async Task RemoveCourse_WithCouponApplied_RecalculatesFinalPriceAsync()
    {
        // Arrange
        var courseA = await CreateCourseAsync("Khóa A", 100_000, publish: true);
        var courseB = await CreateCourseAsync("Khóa B", 200_000, publish: true);
        await CreateCouponAsync("SALE10", 10);
        using var student = await CreateStudentClientAsync();
        await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId = courseA.CourseId });
        await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId = courseB.CourseId });
        var applied = await (await student.PutAsJsonAsync("/api/v1/cart/coupon", new { code = "SALE10" })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(270_000m, applied.GetProperty("finalPrice").GetDecimal());

        // Act
        var response = await student.DeleteAsync($"/api/v1/cart/items/{courseB.CourseId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cart = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(courseA.CourseId, Assert.Single(cart.GetProperty("items").EnumerateArray()).GetProperty("courseId").GetGuid());
        Assert.Equal(100_000m, cart.GetProperty("listTotal").GetDecimal());
        Assert.Equal(10_000m, cart.GetProperty("discountAmount").GetDecimal());
        Assert.Equal(90_000m, cart.GetProperty("finalPrice").GetDecimal());
    }

    [Fact]
    public async Task RemoveCourse_NotInCart_ReturnsUnchangedCartAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 100_000, publish: true);
        using var student = await CreateStudentClientAsync();
        await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId = course.CourseId });

        // Act
        var response = await student.DeleteAsync($"/api/v1/cart/items/{Guid.NewGuid()}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Single((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task ApplyCoupon_LowerCaseCode_AppliesDiscountOnlyToLimitedCourseAsync()
    {
        // Arrange
        var limited = await CreateCourseAsync("Khóa giảm", 100_000, publish: true);
        var other = await CreateCourseAsync("Khóa thường", 100_000, publish: true);
        await CreateCouponAsync("TET-2027", 20, limited.CourseId);
        using var student = await CreateStudentClientAsync();
        await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId = limited.CourseId });
        await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId = other.CourseId });

        // Act
        var response = await student.PutAsJsonAsync("/api/v1/cart/coupon", new { code = " tet-2027 " });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cart = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("TET-2027", cart.GetProperty("couponCode").GetString());
        Assert.Equal(200_000m, cart.GetProperty("listTotal").GetDecimal());
        Assert.Equal(20_000m, cart.GetProperty("discountAmount").GetDecimal());
        Assert.Equal(180_000m, cart.GetProperty("finalPrice").GetDecimal());
        var fetched = await student.GetFromJsonAsync<JsonElement>("/api/v1/cart");
        Assert.Equal(180_000m, fetched.GetProperty("finalPrice").GetDecimal());
    }

    [Fact]
    public async Task ApplyCoupon_ExpiredCoupon_ReturnsExpiredErrorAndKeepsCartAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 100_000, publish: true);
        var coupon = await CreateCouponAsync("OLD", 10);
        await ExpireCouponAsync(coupon, "OLD");
        using var student = await CreateStudentClientAsync();
        await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId = course.CourseId });

        // Act
        var response = await student.PutAsJsonAsync("/api/v1/cart/coupon", new { code = "old" });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("COUPON_EXPIRED", problem.GetProperty("errorCode").GetString());
        Assert.Contains("hết hạn", problem.GetProperty("title").GetString(), StringComparison.Ordinal);
        var cart = await student.GetFromJsonAsync<JsonElement>("/api/v1/cart");
        Assert.Equal(JsonValueKind.Null, cart.GetProperty("couponCode").ValueKind);
        Assert.Equal(100_000m, cart.GetProperty("finalPrice").GetDecimal());
    }

    [Fact]
    public async Task ApplyCoupon_CouponNotForCoursesInCart_ReturnsNotApplicableErrorAsync()
    {
        // Arrange
        var inCart = await CreateCourseAsync("Trong giỏ", 100_000, publish: true);
        var other = await CreateCourseAsync("Khóa khác", 100_000, publish: true);
        await CreateCouponAsync("ONLYOTHER", 10, other.CourseId);
        using var student = await CreateStudentClientAsync();
        await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId = inCart.CourseId });

        // Act
        var response = await student.PutAsJsonAsync("/api/v1/cart/coupon", new { code = "ONLYOTHER" });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("COUPON_NOT_APPLICABLE", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task ApplyCoupon_UnknownOrBlankCode_ReturnsBadRequestAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 100_000, publish: true);
        using var student = await CreateStudentClientAsync();
        await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId = course.CourseId });

        // Act
        var unknown = await student.PutAsJsonAsync("/api/v1/cart/coupon", new { code = "KHONGCO" });
        var blank = await student.PutAsJsonAsync("/api/v1/cart/coupon", new { code = "  " });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Equal("COUPON_NOT_FOUND", (await unknown.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);
        Assert.True((await blank.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty("code", out _));
    }

    [Fact]
    public async Task RemoveCoupon_CouponApplied_RestoresListPriceAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 100_000, publish: true);
        await CreateCouponAsync("SALE50", 50);
        using var student = await CreateStudentClientAsync();
        await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId = course.CourseId });
        await student.PutAsJsonAsync("/api/v1/cart/coupon", new { code = "SALE50" });

        // Act
        var response = await student.DeleteAsync("/api/v1/cart/coupon");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cart = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Null, cart.GetProperty("couponCode").ValueKind);
        Assert.Equal(100_000m, cart.GetProperty("finalPrice").GetDecimal());
    }

    [Fact]
    public async Task GetCart_CouponDeletedAfterApplied_ReturnsListPriceWithCouponNotFoundIssueAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 100_000, publish: true);
        var coupon = await CreateCouponAsync("GONE", 50);
        using var student = await CreateStudentClientAsync();
        await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId = course.CourseId });
        await student.PutAsJsonAsync("/api/v1/cart/coupon", new { code = "GONE" });
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        (await admin.DeleteAsync($"/api/v1/coupons/{coupon}")).EnsureSuccessStatusCode();

        // Act
        var cart = await student.GetFromJsonAsync<JsonElement>("/api/v1/cart");

        // Assert
        Assert.Equal(100_000m, cart.GetProperty("finalPrice").GetDecimal());
        Assert.Equal("COUPON_NOT_FOUND", cart.GetProperty("couponIssue").GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task GetCart_TwoStudents_EachSeesOnlyOwnCartAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 100_000, publish: true);
        using var first = await CreateStudentClientAsync();
        using var second = await CreateStudentClientAsync();
        await first.PostAsJsonAsync("/api/v1/cart/items", new { courseId = course.CourseId });

        // Act
        var secondCart = await second.GetFromJsonAsync<JsonElement>("/api/v1/cart");

        // Assert
        Assert.Empty(secondCart.GetProperty("items").EnumerateArray());
        Assert.Equal(0m, secondCart.GetProperty("finalPrice").GetDecimal());
    }

    [Fact]
    public async Task GetCart_CourseEditedAfterAdded_StillShowsLastApprovedPriceAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Bản đã duyệt", 100_000, publish: true);
        using var student = await CreateStudentClientAsync();
        await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId = course.CourseId });
        (await course.Owner.PutAsJsonAsync($"/api/v1/courses/{course.CourseId}", new { categoryId = course.CategoryId, title = "Bản chờ duyệt lại", price = 999_000 }))
            .EnsureSuccessStatusCode();

        // Act
        var cart = await student.GetFromJsonAsync<JsonElement>("/api/v1/cart");

        // Assert
        var item = Assert.Single(cart.GetProperty("items").EnumerateArray());
        Assert.Equal("Bản đã duyệt", item.GetProperty("title").GetString());
        Assert.Equal(100_000m, item.GetProperty("price").GetDecimal());
    }

    [Fact]
    public async Task Cart_NoTokenOrNotStudent_ReturnsUnauthorizedOrForbiddenOnEveryEndpointAsync()
    {
        // Arrange
        using var guest = Host.CreateClient();
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        var courseId = Guid.NewGuid();

        // Act
        var guestResponses = new[]
        {
            await guest.GetAsync("/api/v1/cart"),
            await guest.PostAsJsonAsync("/api/v1/cart/items", new { courseId }),
            await guest.DeleteAsync($"/api/v1/cart/items/{courseId}"),
            await guest.PutAsJsonAsync("/api/v1/cart/coupon", new { code = "SALE" }),
            await guest.DeleteAsync("/api/v1/cart/coupon"),
        };
        var adminResponses = new[]
        {
            await admin.GetAsync("/api/v1/cart"),
            await admin.PostAsJsonAsync("/api/v1/cart/items", new { courseId }),
            await admin.DeleteAsync($"/api/v1/cart/items/{courseId}"),
            await admin.PutAsJsonAsync("/api/v1/cart/coupon", new { code = "SALE" }),
            await admin.DeleteAsync("/api/v1/cart/coupon"),
        };

        // Assert
        Assert.All(guestResponses, response => Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode));
        Assert.All(adminResponses, response => Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode));
    }

    private async Task AddEnrollmentAsync(Guid studentId, Guid courseId)
    {
        await using var scope = Host.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        dbContext.Set<EnrollmentAggregate>().Add(EnrollmentAggregate.Create(studentId, courseId, DateTimeOffset.UtcNow));
        await dbContext.SaveChangesAsync();
    }

    private async Task<Guid> CreateCouponAsync(string code, int discountPercent, params Guid[] courseIds)
    {
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        var response = await admin.PostAsJsonAsync(
            "/api/v1/coupons",
            new { code, discountPercent, expiresAt = DateTimeOffset.UtcNow.AddDays(10), appliesToAllCourses = courseIds.Length == 0, courseIds });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("couponId").GetGuid();
    }

    private async Task ExpireCouponAsync(Guid couponId, string code)
    {
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        (await admin.PutAsJsonAsync(
            $"/api/v1/coupons/{couponId}",
            new { code, discountPercent = 10, expiresAt = DateTimeOffset.UtcNow.AddDays(-1), appliesToAllCourses = true }))
            .EnsureSuccessStatusCode();
    }

    private async Task<CourseFixture> CreateCourseAsync(string title, int price, bool publish)
    {
        var userId = await Host.CreateUserAsync(RoleNames.Student);
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        (await admin.PostAsync($"/api/v1/users/{userId}/instructor-approval", content: null)).EnsureSuccessStatusCode();
        var owner = await CreateClientAsync(userId);
        var categoryResponse = await admin.PostAsJsonAsync("/api/v1/categories", new { name = $"Lập trình {Guid.NewGuid():N}" });
        var categoryId = (await categoryResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("categoryId").GetGuid();
        var created = await (await owner.PostAsJsonAsync("/api/v1/courses", new { categoryId, title, price })).Content.ReadFromJsonAsync<JsonElement>();
        var courseId = created.GetProperty("courseId").GetGuid();
        if (publish)
        {
            (await owner.PostAsJsonAsync($"/api/v1/courses/{courseId}/lessons", new { lessonTitle = "Bài 1" })).EnsureSuccessStatusCode();
            (await owner.PostAsync($"/api/v1/courses/{courseId}/submission", content: null)).EnsureSuccessStatusCode();
            (await admin.PostAsync($"/api/v1/courses/{courseId}/approval", content: null)).EnsureSuccessStatusCode();
        }

        return new CourseFixture(owner, courseId, categoryId);
    }

    private async Task<HttpClient> CreateStudentClientAsync() => await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Student));

    private async Task<HttpClient> CreateClientAsync(Guid userId)
    {
        var tokens = await Host.LoginAsync(userId);
        var client = Host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.GetProperty("access_token").GetString());
        return client;
    }

    private sealed record CourseFixture(HttpClient Owner, Guid CourseId, Guid CategoryId);
}
