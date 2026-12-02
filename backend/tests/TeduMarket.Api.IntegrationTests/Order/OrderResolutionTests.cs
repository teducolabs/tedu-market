using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TeduMarket.Api.IntegrationTests.Common;
using TeduMarket.Api.IntegrationTests.Identity;
using TeduMarket.Api.IntegrationTests.Notification;
using TeduMarket.Domain.Identity;
using TeduMarket.Infrastructure.Outbox;
using TeduMarket.Infrastructure.Persistence;

namespace TeduMarket.Api.IntegrationTests.Order;

/// <summary>Luồng: Admin Xử lý đơn chuyển Đơn sang Đã thanh toán (tạo Enrollment) hoặc Đã hủy (thu hồi Enrollment), lưu người thực hiện (T51, FR-14, FR-33).</summary>
[Trait("Category", "Integration")]
[Collection(PostgresTestGroup.Name)]
public sealed class OrderResolutionTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
{
    private const string _hookPath = "/api/v1/payments/hook";

    private readonly FakeResendBackchannel _resend = new();
    private IdentityTestHost? _host;

    private IdentityTestHost Host => _host!;

    public async Task InitializeAsync()
    {
        _host = new IdentityTestHost(await postgres.CreateDatabaseAsync(), resend: _resend);
        await Host.RegisterSampleClientAsync();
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
    public async Task Resolve_OnHoldOrderToPaid_CreatesEnrollmentsAndRecordsAdminAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(100_000, 50_000);
        Assert.Equal(HttpStatusCode.BadRequest, (await PostHookAsync(order.Code, 120_000)).StatusCode);
        Assert.Equal("OnHold", await StatusOfAsync(order));
        var (admin, adminId) = await CreateAdminAsync();

        // Act
        var response = await admin.PostAsJsonAsync($"/api/v1/orders/{order.Id}/resolution", new { status = "Paid" });
        await ProcessAsync();

        // Assert
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("OnHold", body.GetProperty("previousStatus").GetString());
        Assert.Equal("Paid", body.GetProperty("status").GetString());
        Assert.Equal("Paid", await StatusOfAsync(order));
        Assert.Equal(2, await CountAsync($"SELECT count(*) FROM enrollments WHERE student_id = '{order.StudentId}'"));
        Assert.Equal(1, await CountAsync(
            $"SELECT count(*) FROM order_resolutions WHERE order_id = '{order.Id}' AND resolved_by_user_id = '{adminId}' AND previous_status = 'OnHold' AND status = 'Paid'"));
        Assert.Single(_resend.Received);
    }

    [Theory]
    [InlineData("Expired")]
    [InlineData("Cancelled")]
    public async Task Resolve_ClosedOrderToPaid_CreatesEnrollmentsAsync(string closedStatus)
    {
        // Arrange
        var order = await CreateOrderAsync(100_000);
        await ExecuteAsync($"UPDATE orders SET status = '{closedStatus}' WHERE order_id = '{order.Id}'");
        var (admin, _) = await CreateAdminAsync();

        // Act
        (await admin.PostAsJsonAsync($"/api/v1/orders/{order.Id}/resolution", new { status = "Paid" })).EnsureSuccessStatusCode();
        await ProcessAsync();

        // Assert
        Assert.Equal("Paid", await StatusOfAsync(order));
        Assert.Equal(1, await CountAsync($"SELECT count(*) FROM enrollments WHERE student_id = '{order.StudentId}'"));
    }

    [Fact]
    public async Task Resolve_PaidOrderWithEnrollmentToCancelled_RevokesEnrollmentsAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(100_000, 50_000);
        (await PostHookAsync(order.Code, order.Total)).EnsureSuccessStatusCode();
        await ProcessAsync();
        Assert.Equal(2, await CountAsync("SELECT count(*) FROM enrollments"));
        var (admin, adminId) = await CreateAdminAsync();

        // Act
        var response = await admin.PostAsJsonAsync($"/api/v1/orders/{order.Id}/resolution", new { status = "Cancelled" });

        // Assert
        response.EnsureSuccessStatusCode();
        Assert.Equal("Cancelled", await StatusOfAsync(order));
        Assert.Equal(0, await CountAsync("SELECT count(*) FROM enrollments"));
        Assert.Equal(1, await CountAsync(
            $"SELECT count(*) FROM order_resolutions WHERE order_id = '{order.Id}' AND resolved_by_user_id = '{adminId}' AND previous_status = 'Paid' AND status = 'Cancelled'"));
        using var student = await CreateClientAsync(order.StudentId);
        Assert.Equal(0, (await student.GetFromJsonAsync<JsonElement>("/api/v1/my-courses")).GetArrayLength());
    }

    [Fact]
    public async Task Resolve_OrderToCancelledBeforeJobRuns_CreatesNoEnrollmentAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(100_000);
        (await PostHookAsync(order.Code, order.Total)).EnsureSuccessStatusCode();
        var (admin, _) = await CreateAdminAsync();
        (await admin.PostAsJsonAsync($"/api/v1/orders/{order.Id}/resolution", new { status = "Cancelled" })).EnsureSuccessStatusCode();

        // Act
        await ProcessAsync();

        // Assert
        Assert.Equal(0, await CountAsync("SELECT count(*) FROM enrollments"));
        Assert.Empty(_resend.Received);
    }

    [Fact]
    public async Task Resolve_CancelOrderWhoseCourseIsAlsoInAnotherPaidOrder_KeepsEnrollmentAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(100_000);
        (await PostHookAsync(order.Code, order.Total)).EnsureSuccessStatusCode();
        await ProcessAsync();
        var courseId = await ScalarAsync<Guid>($"SELECT course_id FROM order_items WHERE order_id = '{order.Id}'");
        var otherOrderId = Guid.NewGuid();
        await ExecuteAsync($"""
            INSERT INTO orders (order_id, order_code, student_id, status, list_total, discount_amount, final_price, idempotency_key, created_at, expires_at)
            VALUES ('{otherOrderId}', 'OTHERCODE2', '{order.StudentId}', 'Paid', 100000, 0, 100000, 'other-key', now(), now());
            INSERT INTO order_items (order_id, course_id, price, final_price) VALUES ('{otherOrderId}', '{courseId}', 100000, 100000);
            """);
        var (admin, _) = await CreateAdminAsync();

        // Act
        (await admin.PostAsJsonAsync($"/api/v1/orders/{order.Id}/resolution", new { status = "Cancelled" })).EnsureSuccessStatusCode();

        // Assert
        Assert.Equal(1, await CountAsync("SELECT count(*) FROM enrollments"));
    }

    [Fact]
    public async Task Resolve_SameOrderByTwoAdminsAtOnce_OnlyOneWinsAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(100_000);
        var (first, _) = await CreateAdminAsync();
        var (second, _) = await CreateAdminAsync();

        // Act
        var responses = await Task.WhenAll(
            Task.Run(() => first.PostAsJsonAsync($"/api/v1/orders/{order.Id}/resolution", new { status = "Paid" })),
            Task.Run(() => second.PostAsJsonAsync($"/api/v1/orders/{order.Id}/resolution", new { status = "Paid" })));
        await ProcessAsync();

        // Assert
        Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.OK));
        Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.BadRequest));
        Assert.Equal(1, await CountAsync("SELECT count(*) FROM order_resolutions"));
        Assert.Equal(1, await CountAsync("SELECT count(*) FROM outbox_messages WHERE type = 'order.paid'"));
        Assert.Equal(1, await CountAsync("SELECT count(*) FROM enrollments"));
    }

    [Fact]
    public async Task Resolve_OrderAlreadyInChosenStatus_ReturnsOrderStatusUnchangedAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(100_000);
        (await PostHookAsync(order.Code, order.Total)).EnsureSuccessStatusCode();
        var (admin, _) = await CreateAdminAsync();

        // Act
        var response = await admin.PostAsJsonAsync($"/api/v1/orders/{order.Id}/resolution", new { status = "Paid" });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("ORDER_STATUS_UNCHANGED", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString());
        Assert.Equal(0, await CountAsync("SELECT count(*) FROM order_resolutions"));
    }

    [Theory]
    [InlineData("OnHold")]
    [InlineData("")]
    public async Task Resolve_StatusNotPaidOrCancelled_ReturnsBadRequestAsync(string status)
    {
        // Arrange
        var order = await CreateOrderAsync(100_000);
        var (admin, _) = await CreateAdminAsync();

        // Act
        var response = await admin.PostAsJsonAsync($"/api/v1/orders/{order.Id}/resolution", new { status });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("New", await StatusOfAsync(order));
    }

    [Fact]
    public async Task Resolve_UnknownOrder_ReturnsNotFoundAsync()
    {
        // Arrange
        var (admin, _) = await CreateAdminAsync();

        // Act
        var response = await admin.PostAsJsonAsync($"/api/v1/orders/{Guid.NewGuid()}/resolution", new { status = "Paid" });

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Resolve_CallerIsStudentOwningTheOrder_ReturnsForbiddenAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(100_000);
        using var student = await CreateClientAsync(order.StudentId);

        // Act
        var response = await student.PostAsJsonAsync($"/api/v1/orders/{order.Id}/resolution", new { status = "Paid" });

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("New", await StatusOfAsync(order));
    }

    [Fact]
    public async Task Resolve_Anonymous_ReturnsUnauthorizedAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(100_000);
        using var anonymous = Host.CreateClient();

        // Act
        var response = await anonymous.PostAsJsonAsync($"/api/v1/orders/{order.Id}/resolution", new { status = "Paid" });

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<(HttpClient Client, Guid UserId)> CreateAdminAsync()
    {
        var adminId = await Host.CreateUserAsync(RoleNames.Admin);
        return (await CreateClientAsync(adminId), adminId);
    }

    private Task<int> ProcessAsync() =>
        Host.Services.GetRequiredService<OutboxProcessor>().ProcessBatchAsync(CancellationToken.None);

    private async Task<HttpResponseMessage> PostHookAsync(string transferContent, decimal amount)
    {
        using var client = Host.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, _hookPath)
        {
            Content = JsonContent.Create(new { transferContent, amount }),
        };
        request.Headers.Add("X-API-Token", IdentityTestHost.PaymentHookApiToken);
        return await client.SendAsync(request);
    }

    private Task<string> StatusOfAsync(OrderInfo order) => ScalarAsync<string>($"SELECT status FROM orders WHERE order_id = '{order.Id}'");

    private Task<int> CountAsync(string sql) => ScalarAsync<int>(sql);

    private async Task<T> ScalarAsync<T>(string sql)
    {
        await using var scope = Host.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return (await dbContext.Database.SqlQueryRaw<T>(sql).ToListAsync()).Single();
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var scope = Host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.ExecuteSqlRawAsync(sql);
    }

    private async Task<OrderInfo> CreateOrderAsync(params int[] prices)
    {
        var studentId = await Host.CreateUserAsync(RoleNames.Student);
        using var student = await CreateClientAsync(studentId);
        for (var index = 0; index < prices.Length; index++)
        {
            var courseId = await CreateCourseAsync(Host, $"Khóa {index + 1}", prices[index]);
            (await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId })).EnsureSuccessStatusCode();
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/orders");
        request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString("N"));
        var response = await student.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var order = await response.Content.ReadFromJsonAsync<JsonElement>();
        return new OrderInfo(order.GetProperty("orderId").GetGuid(), order.GetProperty("orderCode").GetString()!, studentId, prices.Sum());
    }

    private static async Task<Guid> CreateCourseAsync(IdentityTestHost host, string title, int price)
    {
        var userId = await host.CreateUserAsync(RoleNames.Student);
        using var admin = await CreateClientAsync(host, await host.CreateUserAsync(RoleNames.Admin));
        (await admin.PostAsync($"/api/v1/users/{userId}/instructor-approval", content: null)).EnsureSuccessStatusCode();
        using var owner = await CreateClientAsync(host, userId);
        var categoryResponse = await admin.PostAsJsonAsync("/api/v1/categories", new { name = $"Lập trình {Guid.NewGuid():N}" });
        var categoryId = (await categoryResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("categoryId").GetGuid();
        var created = await (await owner.PostAsJsonAsync("/api/v1/courses", new { categoryId, title, price })).Content.ReadFromJsonAsync<JsonElement>();
        var courseId = created.GetProperty("courseId").GetGuid();
        (await owner.PostAsJsonAsync($"/api/v1/courses/{courseId}/lessons", new { lessonTitle = "Bài 1" })).EnsureSuccessStatusCode();
        (await owner.PostAsync($"/api/v1/courses/{courseId}/submission", content: null)).EnsureSuccessStatusCode();
        (await admin.PostAsync($"/api/v1/courses/{courseId}/approval", content: null)).EnsureSuccessStatusCode();
        return courseId;
    }

    private static async Task<HttpClient> CreateClientAsync(IdentityTestHost host, Guid userId)
    {
        var tokens = await host.LoginAsync(userId);
        var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.GetProperty("access_token").GetString());
        return client;
    }

    private Task<HttpClient> CreateClientAsync(Guid userId) => CreateClientAsync(Host, userId);

    private sealed record OrderInfo(Guid Id, string Code, Guid StudentId, int Total);
}
