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

/// <summary>Luồng: Admin Duyệt Khoản chia chờ duyệt → Số dư của Instructor tăng đúng số tiền, không duyệt hai lần, hàng rời danh sách (T61, FR-47, NFR-04).</summary>
[Trait("Category", "Integration")]
[Collection(PostgresTestGroup.Name)]
public sealed class RevenueShareApprovalTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
{
    private const string _pendingUrl = "/api/v1/revenue-shares/pending";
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
    public async Task Approve_PendingShare_IncreasesBalanceByShareAmountAndLeavesListAsync()
    {
        // Arrange
        var order = await CreatePaidOrderAsync(100_000);
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        var shareId = await ScalarAsync<Guid>($"SELECT revenue_share_id FROM revenue_shares WHERE order_id = '{order.Id}'");

        // Act
        var response = await admin.PostAsync(ApprovalUrl(shareId), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(70_000, body.GetProperty("amount").GetDecimal());
        Assert.Equal(70_000, body.GetProperty("balance").GetDecimal());
        Assert.Equal(1, await CountAsync($"SELECT count(*) FROM revenue_shares WHERE revenue_share_id = '{shareId}' AND status = 'ApprovedShare' AND approved_at IS NOT NULL AND approved_by_user_id IS NOT NULL"));
        var list = await (await admin.GetAsync(_pendingUrl)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, list.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Approve_TwoSharesOfSameInstructor_BalanceIsSumOfApprovedAmountsAsync()
    {
        // Arrange
        var first = await CreatePaidOrderAsync(100_000);
        var instructorProfileId = await ScalarAsync<Guid>($"SELECT instructor_profile_id FROM revenue_shares WHERE order_id = '{first.Id}'");
        var second = await CreatePaidOrderAsync(50_000);
        await ExecuteAsync($"UPDATE revenue_shares SET instructor_profile_id = '{instructorProfileId}' WHERE order_id = '{second.Id}'");
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        var firstShareId = await ScalarAsync<Guid>($"SELECT revenue_share_id FROM revenue_shares WHERE order_id = '{first.Id}'");
        var secondShareId = await ScalarAsync<Guid>($"SELECT revenue_share_id FROM revenue_shares WHERE order_id = '{second.Id}'");

        // Act
        (await admin.PostAsync(ApprovalUrl(firstShareId), content: null)).EnsureSuccessStatusCode();
        var response = await admin.PostAsync(ApprovalUrl(secondShareId), content: null);

        // Assert
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(105_000, body.GetProperty("balance").GetDecimal());
    }

    [Fact]
    public async Task Approve_SameShareTwice_SecondIsBadRequestAndBalanceUnchangedAsync()
    {
        // Arrange
        var order = await CreatePaidOrderAsync(100_000);
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        var shareId = await ScalarAsync<Guid>($"SELECT revenue_share_id FROM revenue_shares WHERE order_id = '{order.Id}'");
        (await admin.PostAsync(ApprovalUrl(shareId), content: null)).EnsureSuccessStatusCode();

        // Act
        var response = await admin.PostAsync(ApprovalUrl(shareId), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("REVENUE_SHARE_ALREADY_APPROVED", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Equal(70_000, await ScalarAsync<decimal>("SELECT COALESCE(SUM(amount), 0) FROM revenue_shares WHERE status = 'ApprovedShare'"));
    }

    [Fact]
    public async Task Approve_TwelveParallelCalls_ExactlyOneSucceedsAsync()
    {
        // Arrange
        var order = await CreatePaidOrderAsync(100_000);
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        var shareId = await ScalarAsync<Guid>($"SELECT revenue_share_id FROM revenue_shares WHERE order_id = '{order.Id}'");

        // Act
        var responses = await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => Task.Run(() => admin.PostAsync(ApprovalUrl(shareId), content: null))));

        // Assert
        Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.OK));
        Assert.Equal(11, responses.Count(response => response.StatusCode == HttpStatusCode.BadRequest));
    }

    [Fact]
    public async Task Approve_UnknownShare_IsNotFoundAsync()
    {
        // Arrange
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var response = await admin.PostAsync(ApprovalUrl(Guid.NewGuid()), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData(RoleNames.Student)]
    [InlineData(RoleNames.Instructor)]
    public async Task ApproveAndList_NotAdmin_AreForbiddenAndShareStaysPendingAsync(string role)
    {
        // Arrange
        var order = await CreatePaidOrderAsync(100_000);
        var shareId = await ScalarAsync<Guid>($"SELECT revenue_share_id FROM revenue_shares WHERE order_id = '{order.Id}'");
        using var client = await CreateClientAsync(await Host.CreateUserAsync(role));

        // Act
        var approve = await client.PostAsync(ApprovalUrl(shareId), content: null);
        var list = await client.GetAsync(_pendingUrl);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, approve.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, list.StatusCode);
        Assert.Equal(1, await CountAsync($"SELECT count(*) FROM revenue_shares WHERE revenue_share_id = '{shareId}' AND status = 'PendingShare'"));
    }

    [Fact]
    public async Task ApproveAndList_Anonymous_AreUnauthorizedAsync()
    {
        // Arrange
        using var client = Host.CreateClient();

        // Act
        var approve = await client.PostAsync(ApprovalUrl(Guid.NewGuid()), content: null);
        var list = await client.GetAsync(_pendingUrl);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, approve.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, list.StatusCode);
    }

    [Fact]
    public async Task List_PendingShares_ShowsDetailsOldestFirstAndSkipsApprovedAsync()
    {
        // Arrange
        var older = await CreatePaidOrderAsync(100_000);
        var newer = await CreatePaidOrderAsync(200_000);
        await ExecuteAsync($"UPDATE revenue_shares SET created_at = created_at - interval '1 hour' WHERE order_id = '{older.Id}'");
        var third = await CreatePaidOrderAsync(10_000);
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        var thirdShareId = await ScalarAsync<Guid>($"SELECT revenue_share_id FROM revenue_shares WHERE order_id = '{third.Id}'");
        (await admin.PostAsync(ApprovalUrl(thirdShareId), content: null)).EnsureSuccessStatusCode();

        // Act
        var list = await (await admin.GetAsync(_pendingUrl)).Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.Equal(2, list.GetProperty("totalCount").GetInt32());
        var items = list.GetProperty("items");
        Assert.Equal(older.Code, items[0].GetProperty("orderCode").GetString());
        Assert.Equal(newer.Code, items[1].GetProperty("orderCode").GetString());
        Assert.Equal(70_000, items[0].GetProperty("amount").GetDecimal());
        Assert.Equal(70, items[0].GetProperty("shareRate").GetInt32());
        Assert.Equal("Khóa 1", items[0].GetProperty("courseTitle").GetString());
    }

    private static string ApprovalUrl(Guid revenueShareId) => $"/api/v1/revenue-shares/{revenueShareId}/approval";

    private async Task<OrderInfo> CreatePaidOrderAsync(int price)
    {
        var order = await CreateOrderAsync(new CourseSpec(price, null));
        using var client = Host.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/payments/hook")
        {
            Content = JsonContent.Create(new { transferContent = order.Code, amount = price }),
        };
        request.Headers.Add("X-API-Token", IdentityTestHost.PaymentHookApiToken);
        (await client.SendAsync(request)).EnsureSuccessStatusCode();
        return order;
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
