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

namespace TeduMarket.Api.IntegrationTests.Revenue;

/// <summary>Luồng: Đơn Đã thanh toán (Hook hoặc Xử lý đơn) → sao chép tỷ lệ vào Đơn và ghi Khoản chia chờ duyệt cho từng khóa, cùng transaction (T60, FR-38, NFR-04, NFR-05).</summary>
[Trait("Category", "Integration")]
[Collection(PostgresTestGroup.Name)]
public sealed class RevenueShareTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
{
    private const string _hookPath = "/api/v1/payments/hook";
    private IdentityTestHost? _host;

    private IdentityTestHost Host => _host!;

    public async Task InitializeAsync()
    {
        _host = new IdentityTestHost(await postgres.CreateDatabaseAsync());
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
    public async Task Hook_OrderWithTwoCourses_WritesOnePendingShareEachWithDefaultAndOwnRateAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(new CourseSpec(100_000, null), new CourseSpec(200_000, 50));

        // Act
        var response = await PostHookAsync(order.Code, 300_000);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, await CountAsync($"SELECT count(*) FROM revenue_shares WHERE order_id = '{order.Id}' AND status = 'PendingShare'"));
        Assert.Equal(1, await CountAsync(
            $"SELECT count(*) FROM revenue_shares WHERE order_id = '{order.Id}' AND course_id = '{order.CourseIds[0]}' AND share_rate = 70 AND amount = 70000"));
        Assert.Equal(1, await CountAsync(
            $"SELECT count(*) FROM revenue_shares WHERE order_id = '{order.Id}' AND course_id = '{order.CourseIds[1]}' AND share_rate = 50 AND amount = 100000"));
        Assert.Equal(1, await CountAsync($"SELECT count(*) FROM order_items WHERE order_id = '{order.Id}' AND course_id = '{order.CourseIds[0]}' AND share_rate = 70"));
        Assert.Equal(1, await CountAsync($"SELECT count(*) FROM order_items WHERE order_id = '{order.Id}' AND course_id = '{order.CourseIds[1]}' AND share_rate = 50"));
    }

    [Fact]
    public async Task Hook_PriceNotDivisibleByHundred_RoundsShareAmountDownAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(new CourseSpec(100_001, null));

        // Act
        await PostHookAsync(order.Code, 100_001);

        // Assert
        Assert.Equal(1, await CountAsync($"SELECT count(*) FROM revenue_shares WHERE order_id = '{order.Id}' AND amount = 70000"));
    }

    [Fact]
    public async Task Hook_ShareRateChangedAfterPaid_KeepsCopiedRateOnOrderAndShareAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(new CourseSpec(100_000, 60));
        await PostHookAsync(order.Code, 100_000);

        // Act
        await ExecuteAsync($"UPDATE instructor_profiles SET share_rate = 10 WHERE instructor_profile_id = (SELECT instructor_profile_id FROM courses WHERE course_id = '{order.CourseIds[0]}')");
        await PostHookAsync(order.Code, 100_000);

        // Assert
        Assert.Equal(1, await CountAsync($"SELECT count(*) FROM order_items WHERE order_id = '{order.Id}' AND share_rate = 60"));
        Assert.Equal(1, await CountAsync($"SELECT count(*) FROM revenue_shares WHERE order_id = '{order.Id}' AND share_rate = 60 AND amount = 60000"));
    }

    [Fact]
    public async Task Hook_ShareRateChangedBeforePaid_UsesRateAtPaidTimeAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(new CourseSpec(100_000, 60));
        await ExecuteAsync($"UPDATE instructor_profiles SET share_rate = 40 WHERE instructor_profile_id = (SELECT instructor_profile_id FROM courses WHERE course_id = '{order.CourseIds[0]}')");

        // Act
        await PostHookAsync(order.Code, 100_000);

        // Assert
        Assert.Equal(1, await CountAsync($"SELECT count(*) FROM revenue_shares WHERE order_id = '{order.Id}' AND share_rate = 40 AND amount = 40000"));
    }

    [Fact]
    public async Task Hook_TwelveParallelCalls_WritesExactlyOneShareAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(new CourseSpec(100_000, null));

        // Act
        var responses = await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => Task.Run(() => PostHookAsync(order.Code, 100_000))));

        // Assert
        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        Assert.Equal(1, await CountAsync($"SELECT count(*) FROM revenue_shares WHERE order_id = '{order.Id}'"));
    }

    [Fact]
    public async Task Hook_FailureWhileWritingShare_RollsBackOrderPaidPaymentAndOutboxAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(new CourseSpec(100_000, null));
        await ExecuteAsync("ALTER TABLE revenue_shares ADD CONSTRAINT ck_revenue_shares_force_failure CHECK (false)");

        // Act
        var response = await PostHookAsync(order.Code, 100_000);

        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("New", await ScalarAsync<string>($"SELECT status FROM orders WHERE order_id = '{order.Id}'"));
        Assert.Equal(0, await CountAsync("SELECT count(*) FROM payments"));
        Assert.Equal(0, await CountAsync("SELECT count(*) FROM outbox_messages WHERE type = 'order.paid'"));
        Assert.Equal(0, await CountAsync($"SELECT count(*) FROM order_items WHERE order_id = '{order.Id}' AND share_rate IS NOT NULL"));
    }

    [Fact]
    public async Task Hook_WrongAmount_WritesNoShareAndKeepsRateEmptyAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(new CourseSpec(100_000, null));

        // Act
        var response = await PostHookAsync(order.Code, 90_000);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, await CountAsync("SELECT count(*) FROM revenue_shares"));
        Assert.Equal(0, await CountAsync($"SELECT count(*) FROM order_items WHERE order_id = '{order.Id}' AND share_rate IS NOT NULL"));
    }

    [Fact]
    public async Task Resolve_OnHoldOrderToPaid_WritesPendingSharesAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(new CourseSpec(100_000, null), new CourseSpec(50_000, 20));
        await ExecuteAsync($"UPDATE orders SET status = 'OnHold' WHERE order_id = '{order.Id}'");
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var response = await admin.PostAsJsonAsync($"/api/v1/orders/{order.Id}/resolution", new { status = "Paid" });

        // Assert
        response.EnsureSuccessStatusCode();
        Assert.Equal(1, await CountAsync($"SELECT count(*) FROM revenue_shares WHERE order_id = '{order.Id}' AND course_id = '{order.CourseIds[0]}' AND amount = 70000 AND status = 'PendingShare'"));
        Assert.Equal(1, await CountAsync($"SELECT count(*) FROM revenue_shares WHERE order_id = '{order.Id}' AND course_id = '{order.CourseIds[1]}' AND amount = 10000"));
        Assert.Equal(2, await CountAsync($"SELECT count(*) FROM order_items WHERE order_id = '{order.Id}' AND share_rate IS NOT NULL"));
    }

    [Fact]
    public async Task Resolve_PaidOrderCancelledThenPaidAgain_KeepsSingleShareWithOriginalRateAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(new CourseSpec(100_000, 60));
        await PostHookAsync(order.Code, 100_000);
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        (await admin.PostAsJsonAsync($"/api/v1/orders/{order.Id}/resolution", new { status = "Cancelled" })).EnsureSuccessStatusCode();
        await ExecuteAsync($"UPDATE instructor_profiles SET share_rate = 5 WHERE instructor_profile_id = (SELECT instructor_profile_id FROM courses WHERE course_id = '{order.CourseIds[0]}')");

        // Act
        (await admin.PostAsJsonAsync($"/api/v1/orders/{order.Id}/resolution", new { status = "Paid" })).EnsureSuccessStatusCode();

        // Assert
        Assert.Equal(1, await CountAsync($"SELECT count(*) FROM revenue_shares WHERE order_id = '{order.Id}' AND share_rate = 60 AND amount = 60000"));
        Assert.Equal(1, await CountAsync($"SELECT count(*) FROM order_items WHERE order_id = '{order.Id}' AND share_rate = 60"));
    }

    [Fact]
    public async Task Resolve_OrderToCancelled_WritesNoShareAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(new CourseSpec(100_000, null));
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        (await admin.PostAsJsonAsync($"/api/v1/orders/{order.Id}/resolution", new { status = "Cancelled" })).EnsureSuccessStatusCode();

        // Assert
        Assert.Equal(0, await CountAsync("SELECT count(*) FROM revenue_shares"));
    }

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

    private async Task<int> CountAsync(string sql) => await ScalarAsync<int>(sql);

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

    private async Task<OrderInfo> CreateOrderAsync(params CourseSpec[] specs)
    {
        var studentId = await Host.CreateUserAsync(RoleNames.Student);
        using var student = await CreateClientAsync(studentId);
        var courseIds = new List<Guid>();
        for (var index = 0; index < specs.Length; index++)
        {
            var courseId = await CreateCourseAsync($"Khóa {index + 1}", specs[index].Price);
            if (specs[index].OwnShareRate is { } rate)
            {
                await ExecuteAsync($"UPDATE instructor_profiles SET share_rate = {rate} WHERE instructor_profile_id = (SELECT instructor_profile_id FROM courses WHERE course_id = '{courseId}')");
            }

            (await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId })).EnsureSuccessStatusCode();
            courseIds.Add(courseId);
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/orders");
        request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString("N"));
        var response = await student.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var order = await response.Content.ReadFromJsonAsync<JsonElement>();
        return new OrderInfo(order.GetProperty("orderId").GetGuid(), order.GetProperty("orderCode").GetString()!, courseIds);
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

    private async Task<HttpClient> CreateClientAsync(Guid userId)
    {
        var tokens = await Host.LoginAsync(userId);
        var client = Host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.GetProperty("access_token").GetString());
        return client;
    }

    private sealed record CourseSpec(int Price, int? OwnShareRate);

    private sealed record OrderInfo(Guid Id, string Code, IReadOnlyList<Guid> CourseIds);
}
