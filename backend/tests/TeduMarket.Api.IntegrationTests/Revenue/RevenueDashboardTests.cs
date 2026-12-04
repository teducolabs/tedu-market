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

/// <summary>Luồng: Đơn Đã thanh toán → dashboard Doanh thu theo Instructor và khoảng thời gian; Instructor chỉ thấy của mình (T63, FR-25).</summary>
[Trait("Category", "Integration")]
[Collection(PostgresTestGroup.Name)]
public sealed class RevenueDashboardTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
{
    private const string _revenueUrl = "/api/v1/revenue";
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
    public async Task Get_Admin_TotalEqualsSumOfPaidOrdersAndRowsSplitByInstructorAsync()
    {
        // Arrange
        var first = await CreatePaidOrderAsync(100_000);
        var second = await CreatePaidOrderAsync(40_000);
        await CreateUnpaidOrderAsync(70_000);
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var dashboard = await (await admin.GetAsync(_revenueUrl)).Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        var paidTotal = await ScalarAsync<decimal>("SELECT COALESCE(SUM(final_price), 0) FROM orders WHERE status = 'Paid'");
        Assert.Equal(140_000, paidTotal);
        Assert.Equal(paidTotal, dashboard.GetProperty("totalRevenue").GetDecimal());
        Assert.Equal(140_000, dashboard.GetProperty("items").EnumerateArray().Sum(item => item.GetProperty("revenue").GetDecimal()));
        var firstRow = RowOf(dashboard, await InstructorOfAsync(first));
        Assert.Equal(100_000, firstRow.GetProperty("revenue").GetDecimal());
        Assert.Equal(1, firstRow.GetProperty("orderCount").GetInt32());
        Assert.Equal(70_000, firstRow.GetProperty("shareAmount").GetDecimal());
        Assert.Equal(40_000, RowOf(dashboard, await InstructorOfAsync(second)).GetProperty("revenue").GetDecimal());
    }

    [Fact]
    public async Task Get_Admin_RangeKeepsOnlyOrdersPaidInsideIncludingFromExcludingToAsync()
    {
        // Arrange
        var early = await CreatePaidOrderAsync(10_000);
        var inside = await CreatePaidOrderAsync(20_000);
        var late = await CreatePaidOrderAsync(30_000);
        await SetPaidAtAsync(early, "2026-11-30 23:59:59+00");
        await SetPaidAtAsync(inside, "2026-12-01 00:00:00+00");
        await SetPaidAtAsync(late, "2026-12-08 00:00:00+00");
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var dashboard = await (await admin.GetAsync($"{_revenueUrl}?from=2026-12-01T00:00:00Z&to=2026-12-08T00:00:00Z")).Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.Equal(20_000, dashboard.GetProperty("totalRevenue").GetDecimal());
        Assert.Equal(0, RowOf(dashboard, await InstructorOfAsync(early)).GetProperty("revenue").GetDecimal());
        Assert.Equal(0, RowOf(dashboard, await InstructorOfAsync(late)).GetProperty("revenue").GetDecimal());
    }

    [Fact]
    public async Task Get_Admin_CancelledOrderIsNotCountedAsync()
    {
        // Arrange
        var order = await CreatePaidOrderAsync(50_000);
        await ExecuteAsync($"UPDATE orders SET status = 'Cancelled' WHERE order_id = '{order.Id}'");
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var dashboard = await (await admin.GetAsync(_revenueUrl)).Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.Equal(0, dashboard.GetProperty("totalRevenue").GetDecimal());
    }

    [Fact]
    public async Task Get_Instructor_SeesOnlyOwnRowWithShareAndBalanceAsync()
    {
        // Arrange
        var own = await CreatePaidOrderAsync(100_000);
        await CreatePaidOrderAsync(40_000);
        var ownProfileId = await InstructorOfAsync(own);
        var shareId = await ScalarAsync<Guid>($"SELECT revenue_share_id FROM revenue_shares WHERE order_id = '{own.Id}'");
        using (var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin)))
        {
            (await admin.PostAsync($"/api/v1/revenue-shares/{shareId}/approval", content: null)).EnsureSuccessStatusCode();
            (await admin.PostAsJsonAsync("/api/v1/payouts", new { instructorProfileId = ownProfileId, amount = 20_000 })).EnsureSuccessStatusCode();
        }

        var ownerUserId = await ScalarAsync<Guid>($"SELECT user_id FROM instructor_profiles WHERE instructor_profile_id = '{ownProfileId}'");
        using var instructor = await CreateClientAsync(ownerUserId);

        // Act
        var dashboard = await (await instructor.GetAsync(_revenueUrl)).Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        var row = Assert.Single(dashboard.GetProperty("items").EnumerateArray());
        Assert.Equal(ownProfileId, row.GetProperty("instructorProfileId").GetGuid());
        Assert.Equal(100_000, row.GetProperty("revenue").GetDecimal());
        Assert.Equal(70_000, row.GetProperty("shareAmount").GetDecimal());
        Assert.Equal(50_000, row.GetProperty("balance").GetDecimal());
        Assert.Equal(100_000, dashboard.GetProperty("totalRevenue").GetDecimal());
    }

    [Fact]
    public async Task Get_InstructorAskingOtherInstructorByQuery_StillSeesOnlyOwnAsync()
    {
        // Arrange
        var own = await CreatePaidOrderAsync(100_000);
        var other = await CreatePaidOrderAsync(40_000);
        var otherProfileId = await InstructorOfAsync(other);
        var ownerUserId = await ScalarAsync<Guid>($"SELECT user_id FROM instructor_profiles WHERE instructor_profile_id = '{await InstructorOfAsync(own)}'");
        using var instructor = await CreateClientAsync(ownerUserId);

        // Act
        var dashboard = await (await instructor.GetAsync($"{_revenueUrl}?instructorProfileId={otherProfileId}")).Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.Equal(100_000, dashboard.GetProperty("totalRevenue").GetDecimal());
        Assert.DoesNotContain(dashboard.GetProperty("items").EnumerateArray(), item => item.GetProperty("instructorProfileId").GetGuid() == otherProfileId);
    }

    [Fact]
    public async Task Get_ToNotAfterFrom_IsBadRequestAsync()
    {
        // Arrange
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var response = await admin.GetAsync($"{_revenueUrl}?from=2026-12-08T00:00:00Z&to=2026-12-01T00:00:00Z");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Get_Student_IsForbiddenAsync()
    {
        // Arrange
        using var student = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Student));

        // Act
        var response = await student.GetAsync(_revenueUrl);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Get_Anonymous_IsUnauthorizedAsync()
    {
        // Arrange
        using var client = Host.CreateClient();

        // Act
        var response = await client.GetAsync(_revenueUrl);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static JsonElement RowOf(JsonElement dashboard, Guid instructorProfileId) =>
        dashboard.GetProperty("items").EnumerateArray().Single(item => item.GetProperty("instructorProfileId").GetGuid() == instructorProfileId);

    private Task<Guid> InstructorOfAsync(OrderInfo order) =>
        ScalarAsync<Guid>($"SELECT instructor_profile_id FROM revenue_shares WHERE order_id = '{order.Id}'");

    private Task SetPaidAtAsync(OrderInfo order, string timestamp) =>
        ExecuteAsync($"UPDATE revenue_shares SET created_at = '{timestamp}' WHERE order_id = '{order.Id}'");

    private async Task<OrderInfo> CreatePaidOrderAsync(int price)
    {
        var order = await CreateOrderAsync(price);
        using var client = Host.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/payments/hook")
        {
            Content = JsonContent.Create(new { transferContent = order.Code, amount = price }),
        };
        request.Headers.Add("X-API-Token", IdentityTestHost.PaymentHookApiToken);
        (await client.SendAsync(request)).EnsureSuccessStatusCode();
        return order;
    }

    private Task<OrderInfo> CreateUnpaidOrderAsync(int price) => CreateOrderAsync(price);

    private async Task<OrderInfo> CreateOrderAsync(int price)
    {
        var studentId = await Host.CreateUserAsync(RoleNames.Student);
        using var student = await CreateClientAsync(studentId);
        var courseId = await CreateCourseAsync($"Khóa {Guid.NewGuid():N}", price);
        (await student.PostAsJsonAsync("/api/v1/cart/items", new { courseId })).EnsureSuccessStatusCode();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/orders");
        request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString("N"));
        var response = await student.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var order = await response.Content.ReadFromJsonAsync<JsonElement>();
        return new OrderInfo(order.GetProperty("orderId").GetGuid(), order.GetProperty("orderCode").GetString()!);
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

    private async Task<HttpClient> CreateClientAsync(Guid userId)
    {
        var tokens = await Host.LoginAsync(userId);
        var client = Host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.GetProperty("access_token").GetString());
        return client;
    }

    private sealed record OrderInfo(Guid Id, string Code);
}
