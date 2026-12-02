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
using EnrollmentAggregate = TeduMarket.Domain.Enrollment.Enrollment;
using OrderAggregate = TeduMarket.Domain.Order.Order;

namespace TeduMarket.Api.IntegrationTests.Order;

/// <summary>Luồng: Học viên Checkout Giỏ hàng thành Đơn Mới, idempotent, chặn khóa đã mua hoặc đang trong Đơn, rate limit (T45, FR-08, FR-09, FR-30, NFR-10).</summary>
[Trait("Category", "Integration")]
[Collection(PostgresTestGroup.Name)]
public sealed class CheckoutTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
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
    public async Task Checkout_CartWithCoupon_CreatesNewOrderWithFinalPricesAndEmptiesCartAsync()
    {
        // Arrange
        var courseA = await CreateCourseAsync("Khóa A", 100_000);
        var courseB = await CreateCourseAsync("Khóa B", 200_000);
        await CreateCouponAsync("SALE10", 10, courseA);
        using var student = await CreateStudentClientAsync();
        await AddToCartAsync(student, courseA, courseB);
        (await student.PutAsJsonAsync("/api/v1/cart/coupon", new { code = "SALE10" })).EnsureSuccessStatusCode();

        // Act
        var response = await CheckoutAsync(student, "key-1");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var order = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("New", order.GetProperty("status").GetString());
        Assert.Equal("SALE10", order.GetProperty("couponCode").GetString());
        Assert.Equal(300_000m, order.GetProperty("listTotal").GetDecimal());
        Assert.Equal(10_000m, order.GetProperty("discountAmount").GetDecimal());
        Assert.Equal(290_000m, order.GetProperty("finalPrice").GetDecimal());
        Assert.Equal(10, order.GetProperty("orderCode").GetString()!.Length);
        var items = order.GetProperty("items").EnumerateArray().ToDictionary(item => item.GetProperty("courseId").GetGuid());
        Assert.Equal(90_000m, items[courseA].GetProperty("finalPrice").GetDecimal());
        Assert.Equal(200_000m, items[courseB].GetProperty("finalPrice").GetDecimal());
        var window = order.GetProperty("expiresAt").GetDateTimeOffset() - order.GetProperty("createdAt").GetDateTimeOffset();
        Assert.Equal(TimeSpan.FromMinutes(15), window);
        var cart = await student.GetFromJsonAsync<JsonElement>("/api/v1/cart");
        Assert.Empty(cart.GetProperty("items").EnumerateArray());
        Assert.Equal(JsonValueKind.Null, cart.GetProperty("couponCode").ValueKind);
    }

    [Fact]
    public async Task Checkout_SameIdempotencyKeyTwice_CreatesSingleOrderAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 100_000);
        using var student = await CreateStudentClientAsync();
        await AddToCartAsync(student, course);
        var first = await (await CheckoutAsync(student, "same-key")).Content.ReadFromJsonAsync<JsonElement>();

        // Act
        var secondResponse = await CheckoutAsync(student, "same-key");

        // Assert
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        var second = await secondResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(first.GetProperty("orderId").GetGuid(), second.GetProperty("orderId").GetGuid());
        Assert.Equal(first.GetProperty("orderCode").GetString(), second.GetProperty("orderCode").GetString());
        Assert.Equal(1, await CountOrdersAsync());
    }

    [Fact]
    public async Task Checkout_SameIdempotencyKeyInParallel_CreatesSingleOrderAndReplayReturnsItAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 100_000);
        using var student = await CreateStudentClientAsync();
        await AddToCartAsync(student, course);

        // Act
        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => CheckoutAsync(student, "parallel-key")));

        // Assert
        Assert.All(responses, response => Assert.True(response.StatusCode is HttpStatusCode.OK or HttpStatusCode.Conflict));
        Assert.Contains(responses, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Equal(1, await CountOrdersAsync());
        var replay = await CheckoutAsync(student, "parallel-key");
        Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
    }

    [Fact]
    public async Task Checkout_DifferentKeysInParallelOnSameCart_CreatesSingleOrderAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 100_000);
        using var student = await CreateStudentClientAsync();
        await AddToCartAsync(student, course);

        // Act
        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(attempt => CheckoutAsync(student, $"parallel-{attempt}")));

        // Assert
        Assert.Equal(1, await CountOrdersAsync());
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        Assert.All(
            responses.Where(response => response.StatusCode != HttpStatusCode.OK),
            response => Assert.True(response.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.BadRequest));
    }

    [Fact]
    public async Task Checkout_CourseNoLongerPublished_ReturnsBadRequestAndKeepsCartAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 100_000);
        using var student = await CreateStudentClientAsync();
        await AddToCartAsync(student, course);
        await SetCourseStatusAsync(course, "Rejected");

        // Act
        var response = await CheckoutAsync(student, "key-1");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("COURSE_NOT_AVAILABLE", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString());
        Assert.Equal(0, await CountOrdersAsync());
        Assert.Single((await student.GetFromJsonAsync<JsonElement>("/api/v1/cart")).GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task DeleteCourse_CourseHasOrder_ReturnsBadRequestAndKeepsCourseAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 100_000);
        using var student = await CreateStudentClientAsync();
        await AddToCartAsync(student, course);
        (await CheckoutAsync(student, "key-1")).EnsureSuccessStatusCode();
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var response = await admin.DeleteAsync($"/api/v1/courses/{course}");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("COURSE_HAS_ORDER", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString());
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/v1/courses/{course}")).StatusCode);
    }

    [Fact]
    public async Task Checkout_CourseAlreadyOwned_ReturnsBadRequestAndCreatesNoOrderAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 100_000);
        var studentId = await Host.CreateUserAsync(RoleNames.Student);
        using var student = await CreateClientAsync(studentId);
        await AddToCartAsync(student, course);
        await AddEnrollmentAsync(studentId, course);

        // Act
        var response = await CheckoutAsync(student, "key-1");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("COURSE_ALREADY_OWNED", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString());
        Assert.Equal(0, await CountOrdersAsync());
        Assert.Single((await student.GetFromJsonAsync<JsonElement>("/api/v1/cart")).GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Checkout_CourseInActiveNewOrder_ReturnsBadRequestAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 100_000);
        using var student = await CreateStudentClientAsync();
        await AddToCartAsync(student, course);
        (await CheckoutAsync(student, "key-1")).EnsureSuccessStatusCode();
        await AddToCartAsync(student, course);

        // Act
        var response = await CheckoutAsync(student, "key-2");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("COURSE_IN_ACTIVE_ORDER", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString());
        Assert.Equal(1, await CountOrdersAsync());
    }

    [Fact]
    public async Task Checkout_EmptyCart_ReturnsCartEmptyAsync()
    {
        // Arrange
        using var student = await CreateStudentClientAsync();

        // Act
        var response = await CheckoutAsync(student, "key-1");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("CART_EMPTY", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task Checkout_MissingIdempotencyKey_ReturnsBadRequestOnIdempotencyKeyAsync()
    {
        // Arrange
        using var student = await CreateStudentClientAsync();

        // Act
        var response = await student.PostAsync("/api/v1/orders", content: null);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.True(errors.TryGetProperty("idempotencyKey", out _));
    }

    [Fact]
    public async Task Checkout_ExpiredCouponInCart_ReturnsCouponErrorAndKeepsCartAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 100_000);
        var couponId = await CreateCouponAsync("OLD", 10);
        using var student = await CreateStudentClientAsync();
        await AddToCartAsync(student, course);
        (await student.PutAsJsonAsync("/api/v1/cart/coupon", new { code = "OLD" })).EnsureSuccessStatusCode();
        await ExpireCouponAsync(couponId, "OLD");

        // Act
        var response = await CheckoutAsync(student, "key-1");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("COUPON_EXPIRED", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString());
        Assert.Equal(0, await CountOrdersAsync());
        Assert.Single((await student.GetFromJsonAsync<JsonElement>("/api/v1/cart")).GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Checkout_EleventhRequestWithinMinute_ReturnsTooManyRequestsAsync()
    {
        // Arrange
        using var student = await CreateStudentClientAsync();
        var responses = new List<HttpResponseMessage>();
        for (var attempt = 0; attempt < 10; attempt++)
        {
            responses.Add(await CheckoutAsync(student, $"key-{attempt}"));
        }

        // Act
        var eleventh = await CheckoutAsync(student, "key-10");

        // Assert
        Assert.All(responses, response => Assert.NotEqual(HttpStatusCode.TooManyRequests, response.StatusCode));
        Assert.Equal(HttpStatusCode.TooManyRequests, eleventh.StatusCode);
        Assert.Equal("RATE_LIMITED", (await eleventh.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task Checkout_GuestOrAdmin_ReturnsUnauthorizedOrForbiddenAsync()
    {
        // Arrange
        using var guest = Host.CreateClient();
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var guestResponse = await CheckoutAsync(guest, "key-1");
        var adminResponse = await CheckoutAsync(admin, "key-1");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, guestResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, adminResponse.StatusCode);
    }

    [Fact]
    public async Task Checkout_SameIdempotencyKeyFromAnotherStudent_CreatesSeparateOrderAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 100_000);
        using var first = await CreateStudentClientAsync();
        using var second = await CreateStudentClientAsync();
        await AddToCartAsync(first, course);
        await AddToCartAsync(second, course);

        // Act
        var firstResponse = await CheckoutAsync(first, "shared-key");
        var secondResponse = await CheckoutAsync(second, "shared-key");

        // Assert
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        Assert.Equal(2, await CountOrdersAsync());
    }

    private static Task<HttpResponseMessage> CheckoutAsync(HttpClient client, string idempotencyKey)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/orders");
        request.Headers.Add("Idempotency-Key", idempotencyKey);
        return client.SendAsync(request);
    }

    private static async Task AddToCartAsync(HttpClient student, params Guid[] courseIds)
    {
        foreach (var courseId in courseIds)
        {
            (await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId })).EnsureSuccessStatusCode();
        }
    }

    private async Task<int> CountOrdersAsync()
    {
        await using var scope = Host.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().Set<OrderAggregate>().CountAsync();
    }

    private async Task SetCourseStatusAsync(Guid courseId, string status)
    {
        await using var scope = Host.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlAsync($"UPDATE courses SET status = {status} WHERE course_id = {courseId}");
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

    private async Task<Guid> CreateCourseAsync(string title, int price)
    {
        var userId = await Host.CreateUserAsync(RoleNames.Student);
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        (await admin.PostAsync($"/api/v1/users/{userId}/instructor-approval", content: null)).EnsureSuccessStatusCode();
        using var owner = await CreateClientAsync(userId);
        var categoryResponse = await admin.PostAsJsonAsync("/api/v1/categories", new { name = $"Lập trình {Guid.NewGuid():N}" });
        var categoryId = (await categoryResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("categoryId").GetGuid();
        var created = await (await owner.PostAsJsonAsync("/api/v1/courses", new { categoryId, title, price })).Content.ReadFromJsonAsync<JsonElement>();
        var courseId = created.GetProperty("courseId").GetGuid();
        (await owner.PostAsJsonAsync($"/api/v1/courses/{courseId}/lessons", new { lessonTitle = "Bài 1" })).EnsureSuccessStatusCode();
        (await owner.PostAsync($"/api/v1/courses/{courseId}/submission", content: null)).EnsureSuccessStatusCode();
        (await admin.PostAsync($"/api/v1/courses/{courseId}/approval", content: null)).EnsureSuccessStatusCode();
        return courseId;
    }

    private async Task<HttpClient> CreateStudentClientAsync() => await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Student));

    private async Task<HttpClient> CreateClientAsync(Guid userId)
    {
        var tokens = await Host.LoginAsync(userId);
        var client = Host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.GetProperty("access_token").GetString());
        return client;
    }
}
