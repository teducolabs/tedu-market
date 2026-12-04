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

/// <summary>Luồng: Admin Tạo phiếu chi cho Instructor → Số dư giảm đúng số tiền, không vượt Số dư kể cả khi gọi song song (T62, FR-48, NFR-04).</summary>
[Trait("Category", "Integration")]
[Collection(PostgresTestGroup.Name)]
public sealed class PayoutTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
{
    private const string _payoutsUrl = "/api/v1/payouts";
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
    public async Task Create_AmountWithinBalance_StoresPayoutWithCreatorAndReducesBalanceAsync()
    {
        // Arrange
        var (instructorProfileId, _) = await CreateApprovedShareAsync(100_000);
        var adminId = await Host.CreateUserAsync(RoleNames.Admin);
        using var admin = await CreateClientAsync(adminId);

        // Act
        var response = await admin.PostAsJsonAsync(_payoutsUrl, new { instructorProfileId, amount = 30_000 });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(30_000, body.GetProperty("amount").GetDecimal());
        Assert.Equal(40_000, body.GetProperty("balance").GetDecimal());
        Assert.Equal(adminId, body.GetProperty("createdByUserId").GetGuid());
        Assert.Equal(1, await ScalarAsync<int>($"SELECT count(*)::int FROM payouts WHERE instructor_profile_id = '{instructorProfileId}' AND amount = 30000 AND created_by_user_id = '{adminId}'"));
        var balances = await (await admin.GetAsync("/api/v1/instructor-balances")).Content.ReadFromJsonAsync<JsonElement>();
        var own = balances.EnumerateArray().Single(item => item.GetProperty("instructorProfileId").GetGuid() == instructorProfileId);
        Assert.Equal(40_000, own.GetProperty("balance").GetDecimal());
    }

    [Fact]
    public async Task Create_AmountEqualToBalance_IsAllowedAndBalanceBecomesZeroAsync()
    {
        // Arrange
        var (instructorProfileId, _) = await CreateApprovedShareAsync(100_000);
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var response = await admin.PostAsJsonAsync(_payoutsUrl, new { instructorProfileId, amount = 70_000 });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("balance").GetDecimal());
    }

    [Fact]
    public async Task Create_AmountExceedsBalance_IsBadRequestAndStoresNothingAsync()
    {
        // Arrange
        var (instructorProfileId, _) = await CreateApprovedShareAsync(100_000);
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var response = await admin.PostAsJsonAsync(_payoutsUrl, new { instructorProfileId, amount = 70_001 });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("PAYOUT_EXCEEDS_BALANCE", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Equal(0, await ScalarAsync<int>("SELECT count(*)::int FROM payouts"));
    }

    [Fact]
    public async Task Create_SecondPayoutExceedsRemainingBalance_IsBadRequestAsync()
    {
        // Arrange
        var (instructorProfileId, _) = await CreateApprovedShareAsync(100_000);
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        (await admin.PostAsJsonAsync(_payoutsUrl, new { instructorProfileId, amount = 50_000 })).EnsureSuccessStatusCode();

        // Act
        var response = await admin.PostAsJsonAsync(_payoutsUrl, new { instructorProfileId, amount = 20_001 });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(1, await ScalarAsync<int>("SELECT count(*)::int FROM payouts"));
    }

    [Fact]
    public async Task Create_PendingShareDoesNotCountTowardBalanceAsync()
    {
        // Arrange
        var order = await CreatePaidOrderAsync(100_000);
        var instructorProfileId = await ScalarAsync<Guid>($"SELECT instructor_profile_id FROM revenue_shares WHERE order_id = '{order.Id}'");
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var response = await admin.PostAsJsonAsync(_payoutsUrl, new { instructorProfileId, amount = 1 });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_TwelveParallelPayoutsOfHalfBalance_ExactlyTwoSucceedAsync()
    {
        // Arrange
        var (instructorProfileId, _) = await CreateApprovedShareAsync(100_000);
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var responses = await Task.WhenAll(Enumerable.Range(0, 12).Select(_ =>
            Task.Run(() => admin.PostAsJsonAsync(_payoutsUrl, new { instructorProfileId, amount = 35_000 }))));

        // Assert
        Assert.Equal(2, responses.Count(response => response.StatusCode == HttpStatusCode.OK));
        Assert.Equal(10, responses.Count(response => response.StatusCode == HttpStatusCode.BadRequest));
        Assert.Equal(2, await ScalarAsync<int>("SELECT count(*)::int FROM payouts"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(10.5)]
    public async Task Create_AmountNotPositiveWholeNumber_IsBadRequestAsync(double amount)
    {
        // Arrange
        var (instructorProfileId, _) = await CreateApprovedShareAsync(100_000);
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var response = await admin.PostAsJsonAsync(_payoutsUrl, new { instructorProfileId, amount });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, await ScalarAsync<int>("SELECT count(*)::int FROM payouts"));
    }

    [Fact]
    public async Task Create_UnknownInstructor_IsNotFoundAsync()
    {
        // Arrange
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var response = await admin.PostAsJsonAsync(_payoutsUrl, new { instructorProfileId = Guid.NewGuid(), amount = 1_000 });

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData(RoleNames.Student)]
    [InlineData(RoleNames.Instructor)]
    public async Task Endpoints_NotAdmin_AreForbiddenAndStoreNothingAsync(string role)
    {
        // Arrange
        var (instructorProfileId, _) = await CreateApprovedShareAsync(100_000);
        using var client = await CreateClientAsync(await Host.CreateUserAsync(role));

        // Act
        var create = await client.PostAsJsonAsync(_payoutsUrl, new { instructorProfileId, amount = 1_000 });
        var list = await client.GetAsync(_payoutsUrl);
        var balances = await client.GetAsync("/api/v1/instructor-balances");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, list.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, balances.StatusCode);
        Assert.Equal(0, await ScalarAsync<int>("SELECT count(*)::int FROM payouts"));
    }

    [Fact]
    public async Task Endpoints_Anonymous_AreUnauthorizedAsync()
    {
        // Arrange
        using var client = Host.CreateClient();

        // Act
        var create = await client.PostAsJsonAsync(_payoutsUrl, new { instructorProfileId = Guid.NewGuid(), amount = 1_000 });
        var list = await client.GetAsync(_payoutsUrl);
        var balances = await client.GetAsync("/api/v1/instructor-balances");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, create.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, list.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, balances.StatusCode);
    }

    [Fact]
    public async Task List_Payouts_ShowsNewestFirstWithInstructorNameAsync()
    {
        // Arrange
        var (instructorProfileId, _) = await CreateApprovedShareAsync(100_000);
        await ExecuteAsync($"UPDATE instructor_profiles SET display_name = 'Lan Nguyễn' WHERE instructor_profile_id = '{instructorProfileId}'");
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        (await admin.PostAsJsonAsync(_payoutsUrl, new { instructorProfileId, amount = 10_000 })).EnsureSuccessStatusCode();
        await ExecuteAsync("UPDATE payouts SET created_at = created_at - interval '1 hour'");
        (await admin.PostAsJsonAsync(_payoutsUrl, new { instructorProfileId, amount = 20_000 })).EnsureSuccessStatusCode();

        // Act
        var list = await (await admin.GetAsync(_payoutsUrl)).Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.Equal(2, list.GetProperty("totalCount").GetInt32());
        var items = list.GetProperty("items");
        Assert.Equal(20_000, items[0].GetProperty("amount").GetDecimal());
        Assert.Equal(10_000, items[1].GetProperty("amount").GetDecimal());
        Assert.Equal("Lan Nguyễn", items[0].GetProperty("instructorDisplayName").GetString());
    }

    [Fact]
    public async Task Approve_AfterPayout_BalanceIsApprovedMinusPayoutsAsync()
    {
        // Arrange
        var (instructorProfileId, _) = await CreateApprovedShareAsync(100_000);
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        (await admin.PostAsJsonAsync(_payoutsUrl, new { instructorProfileId, amount = 50_000 })).EnsureSuccessStatusCode();
        var second = await CreatePaidOrderAsync(50_000);
        await ExecuteAsync($"UPDATE revenue_shares SET instructor_profile_id = '{instructorProfileId}' WHERE order_id = '{second.Id}'");
        var secondShareId = await ScalarAsync<Guid>($"SELECT revenue_share_id FROM revenue_shares WHERE order_id = '{second.Id}'");

        // Act
        var response = await admin.PostAsync($"/api/v1/revenue-shares/{secondShareId}/approval", content: null);

        // Assert
        Assert.Equal(55_000, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("balance").GetDecimal());
    }

    /// <summary>Đơn Đã thanh toán 1 khóa, Khoản chia (tỷ lệ chung 70%) đã duyệt; trả Hồ sơ Instructor và Đơn.</summary>
    private async Task<(Guid InstructorProfileId, OrderInfo Order)> CreateApprovedShareAsync(int price)
    {
        var order = await CreatePaidOrderAsync(price);
        var shareId = await ScalarAsync<Guid>($"SELECT revenue_share_id FROM revenue_shares WHERE order_id = '{order.Id}'");
        var instructorProfileId = await ScalarAsync<Guid>($"SELECT instructor_profile_id FROM revenue_shares WHERE order_id = '{order.Id}'");
        using var admin = await CreateClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        (await admin.PostAsync($"/api/v1/revenue-shares/{shareId}/approval", content: null)).EnsureSuccessStatusCode();
        return (instructorProfileId, order);
    }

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
