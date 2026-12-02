using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TeduMarket.Api.IntegrationTests.Common;
using TeduMarket.Api.IntegrationTests.Identity;
using TeduMarket.Domain.Identity;
using TeduMarket.Infrastructure.Persistence;

namespace TeduMarket.Api.IntegrationTests.Order;

/// <summary>Luồng: Hook thanh toán báo tiền về → Đơn Đã thanh toán đúng 1 lần, ghi Payment và OutboxMessage cùng transaction (T47, FR-12, NFR-04, NFR-05, NFR-07).</summary>
[Trait("Category", "Integration")]
[Collection(PostgresTestGroup.Name)]
public sealed class PaymentHookTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
{
    private const string _hookPath = "/api/v1/payments/hook";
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
    public async Task Hook_ValidTokenExactAmount_MarksOrderPaidAndWritesPaymentAndOutboxAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(150_000);

        // Act
        var response = await PostHookAsync(order.Code, 150_000, PaymentHookTokenFor(valid: true), "FT-1");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Paid", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("orderStatus").GetString());
        Assert.Equal("Paid", await ScalarAsync<string>($"SELECT status FROM orders WHERE order_id = '{order.Id}'"));
        Assert.Equal(1, await CountAsync($"SELECT count(*) FROM payments WHERE order_id = '{order.Id}' AND amount = 150000 AND transaction_reference = 'FT-1'"));
        Assert.Equal(1, await CountAsync($"SELECT count(*) FROM outbox_messages WHERE type = 'order.paid' AND payload ->> 'OrderId' = '{order.Id}'"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("wrong-token")]
    public async Task Hook_MissingOrWrongToken_ReturnsInvalidTokenAndChangesNothingAsync(string? token)
    {
        // Arrange
        var order = await CreateOrderAsync(100_000);

        // Act
        var response = await PostHookAsync(order.Code, 100_000, token);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("INVALID_TOKEN", body.GetProperty("errorCode").GetString());
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("errorMessage").GetString()));
        Assert.Equal("New", await ScalarAsync<string>($"SELECT status FROM orders WHERE order_id = '{order.Id}'"));
        Assert.Equal(0, await CountAsync("SELECT count(*) FROM payments"));
        Assert.Equal(0, await CountAsync("SELECT count(*) FROM outbox_messages WHERE type = 'order.paid'"));
    }

    [Fact]
    public async Task Hook_CalledThreeTimes_PaysOnceWithSingleOutboxAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(100_000);

        // Act
        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 3; i++)
        {
            statuses.Add((await PostHookAsync(order.Code, 100_000, PaymentHookTokenFor(valid: true))).StatusCode);
        }

        // Assert
        Assert.All(statuses, status => Assert.Equal(HttpStatusCode.OK, status));
        Assert.Equal(1, await CountAsync($"SELECT count(*) FROM payments WHERE order_id = '{order.Id}'"));
        Assert.Equal(1, await CountAsync("SELECT count(*) FROM outbox_messages WHERE type = 'order.paid'"));
    }

    [Fact]
    public async Task Hook_TwelveParallelCalls_PaysExactlyOnceAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(100_000);

        // Act
        var responses = await Task.WhenAll(Enumerable.Range(0, 12)
            .Select(_ => Task.Run(() => PostHookAsync(order.Code, 100_000, PaymentHookTokenFor(valid: true)))));

        // Assert
        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        Assert.Equal("Paid", await ScalarAsync<string>($"SELECT status FROM orders WHERE order_id = '{order.Id}'"));
        Assert.Equal(1, await CountAsync($"SELECT count(*) FROM payments WHERE order_id = '{order.Id}'"));
        Assert.Equal(1, await CountAsync("SELECT count(*) FROM outbox_messages WHERE type = 'order.paid'"));
    }

    [Fact]
    public async Task Hook_FailureWhileWritingPayment_RollsBackOrderPaidAndOutboxAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(100_000);
        await ExecuteAsync("ALTER TABLE payments ADD CONSTRAINT ck_payments_force_failure CHECK (false)");

        // Act
        var response = await PostHookAsync(order.Code, 100_000, PaymentHookTokenFor(valid: true));

        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("INTERNAL_ERROR", body.GetProperty("errorCode").GetString());
        Assert.Equal("New", await ScalarAsync<string>($"SELECT status FROM orders WHERE order_id = '{order.Id}'"));
        Assert.Equal(0, await CountAsync("SELECT count(*) FROM outbox_messages WHERE type = 'order.paid'"));
    }

    [Fact]
    public async Task Hook_OnHoldOrderExactAmount_MarksPaidAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(100_000);
        await ExecuteAsync($"UPDATE orders SET status = 'OnHold' WHERE order_id = '{order.Id}'");

        // Act
        var response = await PostHookAsync(order.Code, 100_000, PaymentHookTokenFor(valid: true));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Paid", await ScalarAsync<string>($"SELECT status FROM orders WHERE order_id = '{order.Id}'"));
    }

    [Theory]
    [InlineData(99_000, -1_000)]
    [InlineData(101_500, 1_500)]
    public async Task Hook_WrongAmount_RecordsDiscrepancyPutsOrderOnHoldAndReturnsAmountMismatchAsync(int amount, int difference)
    {
        // Arrange
        var order = await CreateOrderAsync(100_000);

        // Act
        var response = await PostHookAsync(order.Code, amount, PaymentHookTokenFor(valid: true), "FT-9");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("AMOUNT_MISMATCH", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString());
        Assert.Equal("OnHold", await StatusOfAsync(order.Id));
        Assert.Equal(1, await CountAsync($"SELECT count(*) FROM payments WHERE order_id = '{order.Id}' AND amount = {amount} AND transaction_reference = 'FT-9'"));
        Assert.Equal(1, await CountAsync(
            $"SELECT count(*) FROM amount_discrepancies d JOIN payments p ON p.payment_id = d.payment_id WHERE d.order_id = '{order.Id}' "
            + $"AND d.expected_amount = 100000 AND d.received_amount = {amount} AND d.amount = {difference}"));
        await AssertNoEnrollmentSideEffectsAsync();
    }

    [Fact]
    public async Task Hook_WrongAmountThenExactAmount_MarksPaidAndKeepsDiscrepancyAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(100_000);
        await PostHookAsync(order.Code, 99_000, PaymentHookTokenFor(valid: true));

        // Act
        var response = await PostHookAsync(order.Code, 100_000, PaymentHookTokenFor(valid: true));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Paid", await StatusOfAsync(order.Id));
        Assert.Equal(2, await CountAsync($"SELECT count(*) FROM payments WHERE order_id = '{order.Id}'"));
        Assert.Equal(1, await CountAsync($"SELECT count(*) FROM amount_discrepancies WHERE order_id = '{order.Id}'"));
        Assert.Equal(1, await CountAsync("SELECT count(*) FROM outbox_messages WHERE type = 'order.paid'"));
    }

    [Fact]
    public async Task Hook_WrongAmountOnPaidOrder_ReturnsOkAndRecordsNothingAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(100_000);
        await PostHookAsync(order.Code, 100_000, PaymentHookTokenFor(valid: true));

        // Act
        var response = await PostHookAsync(order.Code, 50_000, PaymentHookTokenFor(valid: true));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Paid", await StatusOfAsync(order.Id));
        Assert.Equal(1, await CountAsync("SELECT count(*) FROM payments"));
        Assert.Equal(0, await CountAsync("SELECT count(*) FROM amount_discrepancies"));
    }

    [Theory]
    [InlineData("Expired")]
    [InlineData("Cancelled")]
    public async Task Hook_ExactAmountOnClosedOrder_RecordsPaymentPutsOrderOnHoldAndReturnsOkAsync(string status)
    {
        // Arrange
        var order = await CreateOrderAsync(100_000);
        await ExecuteAsync($"UPDATE orders SET status = '{status}' WHERE order_id = '{order.Id}'");

        // Act
        var response = await PostHookAsync(order.Code, 100_000, PaymentHookTokenFor(valid: true));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("OnHold", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("orderStatus").GetString());
        Assert.Equal("OnHold", await StatusOfAsync(order.Id));
        Assert.Equal(1, await CountAsync($"SELECT count(*) FROM payments WHERE order_id = '{order.Id}' AND amount = 100000"));
        Assert.Equal(0, await CountAsync("SELECT count(*) FROM amount_discrepancies"));
        await AssertNoEnrollmentSideEffectsAsync();
    }

    [Fact]
    public async Task Hook_WrongAmountOnExpiredOrder_ReturnsAmountMismatchAndRecordsDiscrepancyAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(100_000);
        await ExecuteAsync($"UPDATE orders SET status = 'Expired' WHERE order_id = '{order.Id}'");

        // Act
        var response = await PostHookAsync(order.Code, 60_000, PaymentHookTokenFor(valid: true));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("AMOUNT_MISMATCH", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString());
        Assert.Equal("OnHold", await StatusOfAsync(order.Id));
        Assert.Equal(1, await CountAsync($"SELECT count(*) FROM amount_discrepancies WHERE order_id = '{order.Id}' AND amount = -40000"));
    }

    [Fact]
    public async Task Hook_TwelveParallelWrongAmountCalls_KeepsOrderOnHoldWithOnePaymentEachAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(100_000);

        // Act
        var responses = await Task.WhenAll(Enumerable.Range(0, 12)
            .Select(_ => Task.Run(() => PostHookAsync(order.Code, 90_000, PaymentHookTokenFor(valid: true)))));

        // Assert
        Assert.All(responses, response => Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode));
        Assert.Equal("OnHold", await StatusOfAsync(order.Id));
        Assert.Equal(12, await CountAsync($"SELECT count(*) FROM payments WHERE order_id = '{order.Id}'"));
        Assert.Equal(12, await CountAsync($"SELECT count(*) FROM amount_discrepancies WHERE order_id = '{order.Id}'"));
    }

    [Fact]
    public async Task Hook_FailureWhileWritingDiscrepancy_RollsBackOrderOnHoldAndPaymentAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(100_000);
        await ExecuteAsync("ALTER TABLE amount_discrepancies ADD CONSTRAINT ck_amount_discrepancies_force_failure CHECK (false)");

        // Act
        var response = await PostHookAsync(order.Code, 90_000, PaymentHookTokenFor(valid: true));

        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("New", await StatusOfAsync(order.Id));
        Assert.Equal(0, await CountAsync("SELECT count(*) FROM payments"));
    }

    [Fact]
    public async Task Hook_UnknownTransferContent_ReturnsOrderNotFoundAsync()
    {
        // Arrange
        var transferContent = "ZZZZZZZZZZ";

        // Act
        var response = await PostHookAsync(transferContent, 100_000, PaymentHookTokenFor(valid: true));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("ORDER_NOT_FOUND", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task Hook_NewOrderPastExpiry_RecordsPaymentPutsOrderOnHoldAndReturnsOkAsync()
    {
        // Arrange
        var order = await CreateOrderAsync(100_000);
        await ExecuteAsync($"UPDATE orders SET expires_at = now() - interval '1 minute' WHERE order_id = '{order.Id}'");

        // Act
        var response = await PostHookAsync(order.Code, 100_000, PaymentHookTokenFor(valid: true));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("OnHold", await StatusOfAsync(order.Id));
        Assert.Equal(1, await CountAsync($"SELECT count(*) FROM payments WHERE order_id = '{order.Id}'"));
        await AssertNoEnrollmentSideEffectsAsync();
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{ not json")]
    public async Task Hook_InvalidBody_ReturnsInvalidRequestInHookFormatAsync(string json)
    {
        // Arrange
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var request = new HttpRequestMessage(HttpMethod.Post, _hookPath) { Content = content };
        request.Headers.Add("X-API-Token", IdentityTestHost.PaymentHookApiToken);
        using var client = Host.CreateClient();

        // Act
        var response = await client.SendAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("INVALID_REQUEST", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task Hook_SixtyFirstRequestWithinMinuteFromSameIp_ReturnsTooManyRequestsAsync()
    {
        // Arrange
        var statuses = new List<HttpStatusCode>();

        // Act
        for (var i = 0; i < 61; i++)
        {
            statuses.Add((await PostHookAsync("ZZZZZZZZZZ", 1_000, "wrong-token")).StatusCode);
        }

        // Assert
        Assert.All(statuses.Take(60), status => Assert.Equal(HttpStatusCode.BadRequest, status));
        Assert.Equal(HttpStatusCode.TooManyRequests, statuses[60]);
    }

    private static string? PaymentHookTokenFor(bool valid) => valid ? IdentityTestHost.PaymentHookApiToken : null;

    private async Task<HttpResponseMessage> PostHookAsync(string transferContent, decimal amount, string? token, string? transactionReference = null)
    {
        using var client = Host.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, _hookPath)
        {
            Content = JsonContent.Create(new { transferContent, amount, transactionReference }),
        };
        if (token is not null)
        {
            request.Headers.Add("X-API-Token", token);
        }

        return await client.SendAsync(request);
    }

    private async Task<string> StatusOfAsync(Guid orderId) => await ScalarAsync<string>($"SELECT status FROM orders WHERE order_id = '{orderId}'");

    // Enrollment tạo từ OutboxMessage `order.paid` (T50): đơn Đang chờ không được sinh sự kiện này, và chưa có bản ghi quyền học nào.
    private async Task AssertNoEnrollmentSideEffectsAsync()
    {
        Assert.Equal(0, await CountAsync("SELECT count(*) FROM outbox_messages WHERE type = 'order.paid'"));
        Assert.Equal(0, await CountAsync("SELECT count(*) FROM enrollments"));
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
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync(sql);
    }

    private async Task<(Guid Id, string Code)> CreateOrderAsync(int price)
    {
        var course = await CreateCourseAsync(price);
        using var student = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Student));
        (await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId = course })).EnsureSuccessStatusCode();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/orders");
        request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString("N"));
        var response = await student.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var order = await response.Content.ReadFromJsonAsync<JsonElement>();
        return (order.GetProperty("orderId").GetGuid(), order.GetProperty("orderCode").GetString()!);
    }

    private async Task<Guid> CreateCourseAsync(int price)
    {
        var userId = await Host.CreateUserAsync(RoleNames.Student);
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        (await admin.PostAsync($"/api/v1/users/{userId}/instructor-approval", content: null)).EnsureSuccessStatusCode();
        using var owner = await CreateClientAsync(userId);
        var categoryResponse = await admin.PostAsJsonAsync("/api/v1/categories", new { name = $"Lập trình {Guid.NewGuid():N}" });
        var categoryId = (await categoryResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("categoryId").GetGuid();
        var created = await (await owner.PostAsJsonAsync("/api/v1/courses", new { categoryId, title = "Khóa A", price })).Content.ReadFromJsonAsync<JsonElement>();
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
}
