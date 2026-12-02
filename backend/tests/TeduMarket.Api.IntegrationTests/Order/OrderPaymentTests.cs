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

/// <summary>Luồng: Học viên lấy Mã QR VietQR và hỏi trạng thái Đơn để Thanh toán (T46, FR-10, FR-11, NFR-08).</summary>
[Trait("Category", "Integration")]
[Collection(PostgresTestGroup.Name)]
public sealed class OrderPaymentTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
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
    public async Task GetPayment_NewOrder_ReturnsQrWithOrderAmountAndTransferContentAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 150_000);
        using var student = await CreateStudentClientAsync();
        var order = await CheckoutAsync(student, "key-1", course);

        // Act
        var response = await student.GetAsync($"/api/v1/orders/{order.GetProperty("orderId").GetGuid()}/payment");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payment = await response.Content.ReadFromJsonAsync<JsonElement>();
        var orderCode = order.GetProperty("orderCode").GetString()!;
        Assert.Equal(150_000m, payment.GetProperty("amount").GetDecimal());
        Assert.Equal(orderCode, payment.GetProperty("transferContent").GetString());
        var qr = payment.GetProperty("qrPayload").GetString()!;
        Assert.Contains("5406150000", qr, StringComparison.Ordinal);
        Assert.Contains("0810" + orderCode, qr, StringComparison.Ordinal);
        Assert.Contains("970422", qr, StringComparison.Ordinal);
        Assert.Contains("0123456789", qr, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetPayment_TwoOrders_ReturnsDistinctTransferContentAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 100_000);
        using var first = await CreateStudentClientAsync();
        using var second = await CreateStudentClientAsync();
        var firstOrder = await CheckoutAsync(first, "key-1", course);
        var secondOrder = await CheckoutAsync(second, "key-1", course);

        // Act
        var firstPayment = await first.GetFromJsonAsync<JsonElement>($"/api/v1/orders/{firstOrder.GetProperty("orderId").GetGuid()}/payment");
        var secondPayment = await second.GetFromJsonAsync<JsonElement>($"/api/v1/orders/{secondOrder.GetProperty("orderId").GetGuid()}/payment");

        // Assert
        Assert.NotEqual(firstPayment.GetProperty("transferContent").GetString(), secondPayment.GetProperty("transferContent").GetString());
    }

    [Fact]
    public async Task GetPayment_OrderPastExpiry_ReturnsBadRequestOrderNotPayableAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 100_000);
        using var student = await CreateStudentClientAsync();
        var orderId = (await CheckoutAsync(student, "key-1", course)).GetProperty("orderId").GetGuid();
        await SetOrderAsync(orderId, "New", DateTimeOffset.UtcNow.AddMinutes(-1));

        // Act
        var response = await student.GetAsync($"/api/v1/orders/{orderId}/payment");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("ORDER_NOT_PAYABLE", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task GetPayment_PaidOrder_ReturnsBadRequestOrderNotPayableAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 100_000);
        using var student = await CreateStudentClientAsync();
        var orderId = (await CheckoutAsync(student, "key-1", course)).GetProperty("orderId").GetGuid();
        await SetOrderAsync(orderId, "Paid", DateTimeOffset.UtcNow.AddMinutes(10));

        // Act
        var response = await student.GetAsync($"/api/v1/orders/{orderId}/payment");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetOrder_OwnOrder_ReturnsCurrentStatusAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 100_000);
        using var student = await CreateStudentClientAsync();
        var orderId = (await CheckoutAsync(student, "key-1", course)).GetProperty("orderId").GetGuid();
        var before = await student.GetFromJsonAsync<JsonElement>($"/api/v1/orders/{orderId}");
        await SetOrderAsync(orderId, "Paid", DateTimeOffset.UtcNow.AddMinutes(10));

        // Act
        var after = await student.GetFromJsonAsync<JsonElement>($"/api/v1/orders/{orderId}");

        // Assert
        Assert.Equal("New", before.GetProperty("status").GetString());
        Assert.Equal("Paid", after.GetProperty("status").GetString());
        Assert.Equal(100_000m, after.GetProperty("finalPrice").GetDecimal());
        Assert.Equal(course, after.GetProperty("items")[0].GetProperty("courseId").GetGuid());
    }

    [Fact]
    public async Task GetOrderAndPayment_OrderOfAnotherStudent_ReturnsNotFoundAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 100_000);
        using var owner = await CreateStudentClientAsync();
        using var other = await CreateStudentClientAsync();
        var orderId = (await CheckoutAsync(owner, "key-1", course)).GetProperty("orderId").GetGuid();

        // Act
        var order = await other.GetAsync($"/api/v1/orders/{orderId}");
        var payment = await other.GetAsync($"/api/v1/orders/{orderId}/payment");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, order.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, payment.StatusCode);
    }

    [Fact]
    public async Task GetOrderAndPayment_UnknownOrder_ReturnsNotFoundAsync()
    {
        // Arrange
        using var student = await CreateStudentClientAsync();

        // Act
        var order = await student.GetAsync($"/api/v1/orders/{Guid.NewGuid()}");
        var payment = await student.GetAsync($"/api/v1/orders/{Guid.NewGuid()}/payment");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, order.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, payment.StatusCode);
    }

    [Fact]
    public async Task GetOrderAndPayment_NoToken_ReturnsUnauthorizedAsync()
    {
        // Arrange
        using var guest = Host.CreateClient();
        var orderId = Guid.NewGuid();

        // Act
        var order = await guest.GetAsync($"/api/v1/orders/{orderId}");
        var payment = await guest.GetAsync($"/api/v1/orders/{orderId}/payment");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, order.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, payment.StatusCode);
    }

    [Fact]
    public async Task GetOrderAndPayment_Admin_ReturnsForbiddenAsync()
    {
        // Arrange
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        var orderId = Guid.NewGuid();

        // Act
        var order = await admin.GetAsync($"/api/v1/orders/{orderId}");
        var payment = await admin.GetAsync($"/api/v1/orders/{orderId}/payment");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, order.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, payment.StatusCode);
    }

    [Fact]
    public async Task GetPayment_TenthRequestAfterCheckoutWithinMinute_ReturnsTooManyRequestsAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa A", 100_000);
        using var student = await CreateStudentClientAsync();
        var orderId = (await CheckoutAsync(student, "key-1", course)).GetProperty("orderId").GetGuid();
        var statuses = new List<HttpStatusCode>();

        // Act
        for (var i = 0; i < 10; i++)
        {
            statuses.Add((await student.GetAsync($"/api/v1/orders/{orderId}/payment")).StatusCode);
        }

        // Assert
        // Checkout đã dùng 1 trong 10 lượt/phút của cùng nhóm.
        Assert.All(statuses.Take(9), status => Assert.Equal(HttpStatusCode.OK, status));
        Assert.Equal(HttpStatusCode.TooManyRequests, statuses[9]);
    }

    private static async Task<JsonElement> CheckoutAsync(HttpClient student, string idempotencyKey, Guid courseId)
    {
        await AddToCartAsync(student, courseId);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/orders");
        request.Headers.Add("Idempotency-Key", idempotencyKey);
        var response = await student.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task SetOrderAsync(Guid orderId, string status, DateTimeOffset expiresAt)
    {
        await using var scope = Host.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlAsync($"UPDATE orders SET status = {status}, expires_at = {expiresAt} WHERE order_id = {orderId}");
    }

    private static async Task AddToCartAsync(HttpClient student, params Guid[] courseIds)
    {
        foreach (var courseId in courseIds)
        {
            (await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId })).EnsureSuccessStatusCode();
        }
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
