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

namespace TeduMarket.Api.IntegrationTests.Order;

/// <summary>Luồng: Học viên xem Lịch sử đơn của mình; Admin xem mọi Đơn kèm Chênh lệch tiền (T52, FR-24, FR-37, NFR-08).</summary>
[Trait("Category", "Integration")]
[Collection(PostgresTestGroup.Name)]
public sealed class OrderListTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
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
    public async Task ListOrderHistory_Student_ReturnsOnlyOwnOrdersNewestFirstWithCourseTitlesAsync()
    {
        // Arrange
        var courseA = await CreateCourseAsync("Khóa A", 100_000);
        var courseB = await CreateCourseAsync("Khóa B", 200_000);
        var courseC = await CreateCourseAsync("Khóa C", 300_000);
        using var student = await CreateStudentClientAsync();
        using var other = await CreateStudentClientAsync();
        var older = await CheckoutAsync(student, "key-1", courseA);
        var newer = await CheckoutAsync(student, "key-2", courseB);
        await CheckoutAsync(other, "key-1", courseC);
        await SetCreatedAtAsync(older.Id, DateTimeOffset.UtcNow.AddHours(-2));

        // Act
        var response = await student.GetAsync("/api/v1/orders");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<JsonElement>();
        var items = page.GetProperty("items");
        Assert.Equal(2, page.GetProperty("totalCount").GetInt32());
        Assert.Equal([newer.Id, older.Id], items.EnumerateArray().Select(order => order.GetProperty("orderId").GetGuid()));
        var first = items[0];
        Assert.Equal("New", first.GetProperty("status").GetString());
        Assert.Equal(200_000m, first.GetProperty("finalPrice").GetDecimal());
        Assert.Equal("Khóa B", first.GetProperty("items")[0].GetProperty("courseTitle").GetString());
        Assert.Equal(courseB, first.GetProperty("items")[0].GetProperty("courseId").GetGuid());
    }

    [Fact]
    public async Task ListOrderHistory_StudentWithoutOrders_ReturnsEmptyPageAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 100_000);
        using var other = await CreateStudentClientAsync();
        await CheckoutAsync(other, "key-1", course);
        using var student = await CreateStudentClientAsync();

        // Act
        var page = await student.GetFromJsonAsync<JsonElement>("/api/v1/orders");

        // Assert
        Assert.Equal(0, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(0, page.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task ListOrderHistory_SecondPage_ReturnsRemainingOrdersAsync()
    {
        // Arrange
        var courseA = await CreateCourseAsync("Khóa A", 100_000);
        var courseB = await CreateCourseAsync("Khóa B", 100_000);
        var courseC = await CreateCourseAsync("Khóa C", 100_000);
        using var student = await CreateStudentClientAsync();
        var first = await CheckoutAsync(student, "key-1", courseA);
        var second = await CheckoutAsync(student, "key-2", courseB);
        var third = await CheckoutAsync(student, "key-3", courseC);
        await SetCreatedAtAsync(first.Id, DateTimeOffset.UtcNow.AddHours(-3));
        await SetCreatedAtAsync(second.Id, DateTimeOffset.UtcNow.AddHours(-2));
        await SetCreatedAtAsync(third.Id, DateTimeOffset.UtcNow.AddHours(-1));

        // Act
        var page = await student.GetFromJsonAsync<JsonElement>("/api/v1/orders?pageNumber=2&pageSize=2");

        // Assert
        Assert.Equal(3, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(first.Id, Assert.Single(page.GetProperty("items").EnumerateArray()).GetProperty("orderId").GetGuid());
    }

    [Fact]
    public async Task ListOrderHistory_InvalidPaging_ReturnsBadRequestAsync()
    {
        // Arrange
        using var student = await CreateStudentClientAsync();

        // Act
        var response = await student.GetAsync("/api/v1/orders?pageSize=51");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ListOrderHistory_GuestOrAdmin_ReturnsUnauthorizedOrForbiddenAsync()
    {
        // Arrange
        using var guest = Host.CreateClient();
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var guestResponse = await guest.GetAsync("/api/v1/orders");
        var adminResponse = await admin.GetAsync("/api/v1/orders");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, guestResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, adminResponse.StatusCode);
    }

    [Fact]
    public async Task ListManagedOrders_Admin_ReturnsEveryStudentsOrdersWithHoldAndExpiredFirstAsync()
    {
        // Arrange
        var courses = new[]
        {
            await CreateCourseAsync("Khóa A", 100_000), await CreateCourseAsync("Khóa B", 100_000),
            await CreateCourseAsync("Khóa C", 100_000), await CreateCourseAsync("Khóa D", 100_000),
        };
        var orders = new List<(Guid Id, string Code)>();
        foreach (var course in courses)
        {
            var userId = await Host.CreateUserAsync(RoleNames.Student);
            using var student = await CreateClientAsync(userId);
            orders.Add(await CheckoutAsync(student, "key-1", course));
        }

        // Cũ nhất là Đang chờ, kế đó Hết hạn mới hơn; Mới và Đã thanh toán mới nhất nhưng xếp sau.
        await SetOrderAsync(orders[0].Id, "OnHold", DateTimeOffset.UtcNow.AddHours(-4));
        await SetOrderAsync(orders[1].Id, "Expired", DateTimeOffset.UtcNow.AddHours(-3));
        await SetOrderAsync(orders[2].Id, "Paid", DateTimeOffset.UtcNow.AddHours(-2));
        await SetOrderAsync(orders[3].Id, "New", DateTimeOffset.UtcNow.AddHours(-1));
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var page = await admin.GetFromJsonAsync<JsonElement>("/api/v1/managed-orders");

        // Assert
        Assert.Equal(4, page.GetProperty("totalCount").GetInt32());
        var listed = page.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(
            [orders[1].Id, orders[0].Id, orders[3].Id, orders[2].Id],
            listed.Select(order => order.GetProperty("orderId").GetGuid()));
        Assert.Equal(orders[1].Code, listed[0].GetProperty("transferContent").GetString());
        Assert.False(string.IsNullOrEmpty(listed[0].GetProperty("studentEmail").GetString()));
        Assert.Equal("Khóa B", listed[0].GetProperty("items")[0].GetProperty("courseTitle").GetString());
        Assert.All(listed, order => Assert.Equal(0, order.GetProperty("amountDiscrepancies").GetArrayLength()));
    }

    [Fact]
    public async Task ListManagedOrders_StatusFilter_ReturnsOnlyThatStatusAsync()
    {
        // Arrange
        var courseA = await CreateCourseAsync("Khóa A", 100_000);
        var courseB = await CreateCourseAsync("Khóa B", 100_000);
        using var first = await CreateStudentClientAsync();
        using var second = await CreateStudentClientAsync();
        var paid = await CheckoutAsync(first, "key-1", courseA);
        await CheckoutAsync(second, "key-1", courseB);
        await SetOrderAsync(paid.Id, "Paid", DateTimeOffset.UtcNow.AddMinutes(10));
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var page = await admin.GetFromJsonAsync<JsonElement>("/api/v1/managed-orders?status=Paid");

        // Assert
        Assert.Equal(1, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(paid.Id, Assert.Single(page.GetProperty("items").EnumerateArray()).GetProperty("orderId").GetGuid());
    }

    [Fact]
    public async Task ListManagedOrders_UnknownStatus_ReturnsBadRequestAsync()
    {
        // Arrange
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var response = await admin.GetAsync("/api/v1/managed-orders?status=Pending");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(-30_000)]
    [InlineData(40_000)]
    public async Task ListManagedOrders_OnHoldOrderFromWrongAmount_ShowsAmountDiscrepancyAsync(int difference)
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 100_000);
        using var student = await CreateStudentClientAsync();
        var order = await CheckoutAsync(student, "key-1", course);
        Assert.Equal(HttpStatusCode.BadRequest, (await PostHookAsync(order.Code, 100_000 + difference)).StatusCode);
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var page = await admin.GetFromJsonAsync<JsonElement>("/api/v1/managed-orders?status=OnHold");

        // Assert
        var listed = Assert.Single(page.GetProperty("items").EnumerateArray());
        Assert.Equal("OnHold", listed.GetProperty("status").GetString());
        var discrepancy = Assert.Single(listed.GetProperty("amountDiscrepancies").EnumerateArray());
        Assert.Equal(difference, discrepancy.GetProperty("amount").GetDecimal());
        Assert.Equal(100_000m, discrepancy.GetProperty("expectedAmount").GetDecimal());
        Assert.Equal(100_000m + difference, discrepancy.GetProperty("receivedAmount").GetDecimal());
    }

    [Fact]
    public async Task ListManagedOrders_StudentGuestOrInstructor_ReturnsForbiddenOrUnauthorizedAsync()
    {
        // Arrange
        using var guest = Host.CreateClient();
        using var student = await CreateStudentClientAsync();
        using var instructor = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Instructor));

        // Act
        var guestResponse = await guest.GetAsync("/api/v1/managed-orders");
        var studentResponse = await student.GetAsync("/api/v1/managed-orders");
        var instructorResponse = await instructor.GetAsync("/api/v1/managed-orders");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, guestResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, studentResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, instructorResponse.StatusCode);
    }

    private async Task<HttpResponseMessage> PostHookAsync(string transferContent, decimal amount)
    {
        using var client = Host.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/payments/hook")
        {
            Content = JsonContent.Create(new { transferContent, amount }),
        };
        request.Headers.Add("X-API-Token", IdentityTestHost.PaymentHookApiToken);
        return await client.SendAsync(request);
    }

    private static async Task<(Guid Id, string Code)> CheckoutAsync(HttpClient student, string idempotencyKey, Guid courseId)
    {
        (await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId })).EnsureSuccessStatusCode();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/orders");
        request.Headers.Add("Idempotency-Key", idempotencyKey);
        var response = await student.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var order = await response.Content.ReadFromJsonAsync<JsonElement>();
        return (order.GetProperty("orderId").GetGuid(), order.GetProperty("orderCode").GetString()!);
    }

    private async Task SetCreatedAtAsync(Guid orderId, DateTimeOffset createdAt)
    {
        await using var scope = Host.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlAsync($"UPDATE orders SET created_at = {createdAt} WHERE order_id = {orderId}");
    }

    private async Task SetOrderAsync(Guid orderId, string status, DateTimeOffset createdAt)
    {
        await using var scope = Host.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var expiresAt = createdAt.AddMinutes(15);
        await dbContext.Database.ExecuteSqlAsync($"UPDATE orders SET status = {status}, created_at = {createdAt}, expires_at = {expiresAt} WHERE order_id = {orderId}");
    }

    private async Task<HttpClient> CreateStudentClientAsync() => await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Student));

    private async Task<HttpClient> CreateClientAsync(Guid userId)
    {
        var tokens = await Host.LoginAsync(userId);
        var client = Host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.GetProperty("access_token").GetString());
        return client;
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
}
