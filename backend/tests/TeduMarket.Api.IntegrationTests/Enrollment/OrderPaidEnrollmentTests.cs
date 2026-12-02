using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using TeduMarket.Api.IntegrationTests.Common;
using TeduMarket.Api.IntegrationTests.Identity;
using TeduMarket.Api.IntegrationTests.Notification;
using TeduMarket.Domain.Identity;
using TeduMarket.Domain.Outbox;
using TeduMarket.Infrastructure.Outbox;
using TeduMarket.Infrastructure.Persistence;

namespace TeduMarket.Api.IntegrationTests.Enrollment;

/// <summary>Luồng: Hook → Đơn Đã thanh toán → Outbox tạo Enrollment đúng 1 lần và gửi email hoàn thành Đơn; race và crash (T50, FR-14, NFR-02, NFR-04, NFR-05).</summary>
[Trait("Category", "Integration")]
[Collection(PostgresTestGroup.Name)]
public sealed class OrderPaidEnrollmentTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
{
    private const string _hookPath = "/api/v1/payments/hook";

    private readonly FakeResendBackchannel _resend = new();
    private readonly FakeTimeProvider _clock = new(DateTimeOffset.UtcNow);
    private string _connectionString = string.Empty;
    private IdentityTestHost? _host;

    private IdentityTestHost Host => _host!;

    public async Task InitializeAsync()
    {
        _connectionString = await postgres.CreateDatabaseAsync();
        await StartHostAsync();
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
    public async Task ProcessBatch_PaidOrderWithTwoCourses_CreatesEnrollmentsAndSendsCompletionEmailAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(100_000, 50_000);
        await PayAsync(order);

        // Act
        await ProcessAsync();

        // Assert
        Assert.Equal(2, await CountAsync($"SELECT count(*) FROM enrollments WHERE student_id = '{order.StudentId}'"));
        var sent = Assert.Single(_resend.Received);
        Assert.Equal(order.StudentEmail, sent.Body.GetProperty("to")[0].GetString());
        var html = sent.Body.GetProperty("html").GetString()!;
        Assert.Contains(order.Code, html, StringComparison.Ordinal);
        Assert.Contains("Khóa 1", html, StringComparison.Ordinal);
        Assert.Contains("Khóa 2", html, StringComparison.Ordinal);
        Assert.Contains("150.000", html, StringComparison.Ordinal);
        Assert.Contains("https://hoc.example.test/my-courses", html, StringComparison.Ordinal);
        Assert.Equal(OutboxMessageStatus.Processed, (await GetOrderPaidMessageAsync()).Status);
    }

    [Fact]
    public async Task ProcessBatch_PaidOrder_EnrollmentAppearsInMyCoursesAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(100_000);
        await PayAsync(order);

        // Act
        await ProcessAsync();

        // Assert
        using var student = await CreateClientAsync(order.StudentId);
        var courses = await student.GetFromJsonAsync<JsonElement>("/api/v1/my-courses");
        Assert.Equal(1, courses.GetArrayLength());
        Assert.Equal("Khóa 1", courses[0].GetProperty("title").GetString());
    }

    [Fact]
    public async Task ProcessBatch_MessageDeliveredAgain_CreatesNoDuplicateEnrollmentAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(100_000, 50_000);
        await PayAsync(order);
        await ProcessAsync();
        await ExecuteAsync("UPDATE outbox_messages SET status = 'Pending', processed_at = NULL WHERE type = 'order.paid'");

        // Act
        await ProcessAsync();

        // Assert
        Assert.Equal(2, await CountAsync("SELECT count(*) FROM enrollments"));
        Assert.Equal(OutboxMessageStatus.Processed, (await GetOrderPaidMessageAsync()).Status);
        Assert.Equal(2, _resend.Received.Count);
        Assert.Equal(_resend.Received.First().IdempotencyKey, _resend.Received.Last().IdempotencyKey);
    }

    [Fact]
    public async Task ProcessBatch_TwentyConcurrentHooks_PaysOnceAndCreatesOneEnrollmentPerCourseAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(100_000, 50_000);

        // Act
        var responses = await Task.WhenAll(Enumerable.Range(0, 20)
            .Select(_ => Task.Run(() => PostHookAsync(order.Code, 150_000))));
        await ProcessAsync();
        await ProcessAsync();

        // Assert
        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        Assert.Equal(1, await CountAsync($"SELECT count(*) FROM orders WHERE order_id = '{order.Id}' AND status = 'Paid'"));
        Assert.Equal(1, await CountAsync("SELECT count(*) FROM payments"));
        Assert.Equal(1, await CountAsync("SELECT count(*) FROM outbox_messages WHERE type = 'order.paid'"));
        Assert.Equal(2, await CountAsync("SELECT count(*) FROM enrollments"));
        Assert.Single(_resend.Received);
    }

    [Fact]
    public async Task ProcessBatch_HostRestartedBetweenPaidAndJob_NewInstanceCreatesAllEnrollmentsAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(100_000, 50_000);
        await PayAsync(order);
        Assert.Equal(0, await CountAsync("SELECT count(*) FROM enrollments"));
        await Host.DisposeAsync();
        await StartHostAsync();

        // Act
        await ProcessAsync();

        // Assert
        Assert.Equal(2, await CountAsync($"SELECT count(*) FROM enrollments WHERE student_id = '{order.StudentId}'"));
        Assert.Equal(OutboxMessageStatus.Processed, (await GetOrderPaidMessageAsync()).Status);
    }

    [Fact]
    public async Task ProcessBatch_ResendFails_EnrollmentsStayAndRetrySendsEmailWithoutDuplicatesAsync()
    {
        // Arrange
        _resend.StatusCode = HttpStatusCode.InternalServerError;
        var order = await CreateOrderAsync(100_000);
        await PayAsync(order);
        await ProcessAsync();
        var afterFailure = await GetOrderPaidMessageAsync();
        _resend.StatusCode = HttpStatusCode.OK;
        _clock.Advance(OutboxMessage.BaseRetryDelay + TimeSpan.FromSeconds(1));

        // Act
        await ProcessAsync();

        // Assert
        Assert.Equal(OutboxMessageStatus.Pending, afterFailure.Status);
        Assert.Equal(1, afterFailure.AttemptCount);
        Assert.Equal(1, await CountAsync("SELECT count(*) FROM enrollments"));
        Assert.Equal(OutboxMessageStatus.Processed, (await GetOrderPaidMessageAsync()).Status);
        Assert.Equal(2, _resend.Received.Count);
    }

    [Fact]
    public async Task ProcessBatch_PaidToEnrollment_TakesAtMostThirtySecondsAsync()
    {
        // Arrange
        await using var host = new IdentityTestHost(await postgres.CreateDatabaseAsync(), resend: _resend);
        await host.RegisterSampleClientAsync();
        var order = await CreateOrderAsync(host, 100_000);
        (await PostHookAsync(host, order.Code, 100_000)).EnsureSuccessStatusCode();
        var paidAt = DateTimeOffset.UtcNow;

        // Act
        while (await ProcessAsync(host) == 0)
        {
            await Task.Delay(50);
        }

        // Assert
        var enrolledAt = await ScalarAsync<DateTimeOffset>(host, "SELECT enrolled_at FROM enrollments");
        Assert.True(enrolledAt - paidAt <= TimeSpan.FromSeconds(30));
    }

    private async Task StartHostAsync()
    {
        _host = new IdentityTestHost(_connectionString, resend: _resend, clock: _clock);
    }

    private Task<int> ProcessAsync() => ProcessAsync(Host);

    private static Task<int> ProcessAsync(IdentityTestHost host) =>
        host.Services.GetRequiredService<OutboxProcessor>().ProcessBatchAsync(CancellationToken.None);

    private async Task PayAsync(OrderInfo order) =>
        (await PostHookAsync(order.Code, order.Total)).EnsureSuccessStatusCode();

    private Task<HttpResponseMessage> PostHookAsync(string transferContent, decimal amount) => PostHookAsync(Host, transferContent, amount);

    private static async Task<HttpResponseMessage> PostHookAsync(IdentityTestHost host, string transferContent, decimal amount)
    {
        using var client = host.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, _hookPath)
        {
            Content = JsonContent.Create(new { transferContent, amount }),
        };
        request.Headers.Add("X-API-Token", IdentityTestHost.PaymentHookApiToken);
        return await client.SendAsync(request);
    }

    private async Task<OutboxMessage> GetOrderPaidMessageAsync()
    {
        await using var scope = Host.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().Set<OutboxMessage>()
            .AsNoTracking()
            .SingleAsync(message => message.Type == "order.paid");
    }

    private Task<int> CountAsync(string sql) => ScalarAsync<int>(Host, sql);

    private static async Task<T> ScalarAsync<T>(IdentityTestHost host, string sql)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return (await dbContext.Database.SqlQueryRaw<T>(sql).ToListAsync()).Single();
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var scope = Host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.ExecuteSqlRawAsync(sql);
    }

    private Task<OrderInfo> CreateOrderAsync(params int[] prices) => CreateOrderAsync(Host, prices);

    private static async Task<OrderInfo> CreateOrderAsync(IdentityTestHost host, params int[] prices)
    {
        var studentId = await host.CreateUserAsync(RoleNames.Student);
        using var student = await CreateClientAsync(host, studentId);
        for (var index = 0; index < prices.Length; index++)
        {
            var courseId = await CreateCourseAsync(host, $"Khóa {index + 1}", prices[index]);
            (await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId })).EnsureSuccessStatusCode();
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/orders");
        request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString("N"));
        var response = await student.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var order = await response.Content.ReadFromJsonAsync<JsonElement>();
        var email = await ScalarAsync<string>(host, $"SELECT email FROM users WHERE id = '{studentId}'");
        return new OrderInfo(
            order.GetProperty("orderId").GetGuid(), order.GetProperty("orderCode").GetString()!, studentId, email, prices.Sum());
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

    private Task<HttpClient> CreateClientAsync(Guid userId) => CreateClientAsync(Host, userId);

    private static async Task<HttpClient> CreateClientAsync(IdentityTestHost host, Guid userId)
    {
        var tokens = await host.LoginAsync(userId);
        var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.GetProperty("access_token").GetString());
        return client;
    }

    private sealed record OrderInfo(Guid Id, string Code, Guid StudentId, string StudentEmail, int Total);
}
