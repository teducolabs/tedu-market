using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using TeduMarket.Api.IntegrationTests.Common;
using TeduMarket.Api.IntegrationTests.Identity;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Api.IntegrationTests.Course;

/// <summary>Luồng: App quản trị đọc danh sách Khóa học theo vai trò và nạp lại một khóa để sửa (T33, FR-19, FR-22, NFR-08).</summary>
[Trait("Category", "Integration")]
[Collection(PostgresTestGroup.Name)]
public sealed class ManagedCourseTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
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
    public async Task List_Instructor_ReturnsOnlyOwnCoursesInEveryStatusAsync()
    {
        // Arrange
        var categoryId = await CreateCategoryAsync("Lập trình");
        var mine = await CreateInstructorAsync();
        var other = await CreateInstructorAsync();
        using var mineClient = await CreateAuthorizedClientAsync(mine.UserId);
        using var otherClient = await CreateAuthorizedClientAsync(other.UserId);
        var draftId = await CreateCourseAsync(mineClient, categoryId, "Khóa nháp");
        await CreateCourseAsync(otherClient, categoryId, "Khóa của người khác");

        // Act
        var response = await mineClient.GetAsync("/api/v1/managed-courses");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var item = Assert.Single(body.GetProperty("items").EnumerateArray());
        Assert.Equal(draftId, item.GetProperty("courseId").GetGuid());
        Assert.Equal("Draft", item.GetProperty("status").GetString());
        Assert.Equal("Lập trình", item.GetProperty("categoryName").GetString());
        Assert.Equal(mine.ProfileId, item.GetProperty("instructorProfileId").GetGuid());
        Assert.Equal(1, body.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task List_Admin_ReturnsEveryInstructorCourseNewestFirstWithPagingAsync()
    {
        // Arrange
        var categoryId = await CreateCategoryAsync("Thiết kế");
        var first = await CreateInstructorAsync();
        var second = await CreateInstructorAsync();
        using var firstClient = await CreateAuthorizedClientAsync(first.UserId);
        using var secondClient = await CreateAuthorizedClientAsync(second.UserId);
        await CreateCourseAsync(firstClient, categoryId, "Khóa cũ");
        var newestId = await CreateCourseAsync(secondClient, categoryId, "Khóa mới");
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var all = await (await admin.GetAsync("/api/v1/managed-courses")).Content.ReadFromJsonAsync<JsonElement>();
        var secondPage = await (await admin.GetAsync("/api/v1/managed-courses?pageNumber=2&pageSize=1")).Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.Equal(2, all.GetProperty("totalCount").GetInt32());
        Assert.Equal(newestId, all.GetProperty("items")[0].GetProperty("courseId").GetGuid());
        var olderItem = Assert.Single(secondPage.GetProperty("items").EnumerateArray());
        Assert.Equal("Khóa cũ", olderItem.GetProperty("title").GetString());
    }

    [Fact]
    public async Task List_InstructorSeesRejectedAndPendingCoursesThatPublicListHidesAsync()
    {
        // Arrange
        var categoryId = await CreateCategoryAsync("Marketing");
        var instructor = await CreateInstructorAsync();
        using var client = await CreateAuthorizedClientAsync(instructor.UserId);
        var courseId = await CreateCourseAsync(client, categoryId, "Chờ duyệt");
        await client.PostAsJsonAsync($"/api/v1/courses/{courseId}/lessons", new { lessonTitle = "Bài 1" });
        (await client.PostAsync($"/api/v1/courses/{courseId}/submission", content: null)).EnsureSuccessStatusCode();

        // Act
        var managed = await (await client.GetAsync("/api/v1/managed-courses")).Content.ReadFromJsonAsync<JsonElement>();
        var publicList = await (await Host.CreateClient().GetAsync("/api/v1/courses")).Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.Equal("PendingApproval", Assert.Single(managed.GetProperty("items").EnumerateArray()).GetProperty("status").GetString());
        Assert.Equal(0, publicList.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task List_FilterByStatus_ReturnsOnlyThatStatusAsync()
    {
        // Arrange
        var categoryId = await CreateCategoryAsync("Lập trình");
        var instructor = await CreateInstructorAsync();
        using var client = await CreateAuthorizedClientAsync(instructor.UserId);
        await CreateCourseAsync(client, categoryId, "Còn nháp");
        var pendingId = await CreateCourseAsync(client, categoryId, "Đã gửi");
        await client.PostAsJsonAsync($"/api/v1/courses/{pendingId}/lessons", new { lessonTitle = "Bài 1" });
        (await client.PostAsync($"/api/v1/courses/{pendingId}/submission", content: null)).EnsureSuccessStatusCode();

        // Act
        var body = await (await client.GetAsync("/api/v1/managed-courses?status=PendingApproval")).Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        var item = Assert.Single(body.GetProperty("items").EnumerateArray());
        Assert.Equal(pendingId, item.GetProperty("courseId").GetGuid());
        Assert.Equal(1, body.GetProperty("totalCount").GetInt32());
    }

    [Theory]
    [InlineData("lap trinh", 1)]
    [InlineData("LẬP", 1)]
    [InlineData("100%", 1)]
    [InlineData("%", 1)]
    [InlineData("_", 1)]
    [InlineData("'; DROP TABLE courses; --", 0)]
    [InlineData("khong co", 0)]
    public async Task List_SearchByTitle_MatchesContainedTextIgnoringCaseAndDiacriticsAndWildcardsAsync(string searchText, int expectedCount)
    {
        // Arrange
        var categoryId = await CreateCategoryAsync("Lập trình");
        var instructor = await CreateInstructorAsync();
        using var client = await CreateAuthorizedClientAsync(instructor.UserId);
        await CreateCourseAsync(client, categoryId, "Lập trình 100% thực chiến_1");

        // Act
        var body = await (await client.GetAsync($"/api/v1/managed-courses?q={Uri.EscapeDataString(searchText)}")).Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.Equal(expectedCount, body.GetProperty("totalCount").GetInt32());
        Assert.Equal(1, await CountAsync(client));
    }

    [Fact]
    public async Task List_LikeWildcardsInSearchText_AreLiteralNotPatternsAsync()
    {
        // Arrange
        var categoryId = await CreateCategoryAsync("Lập trình");
        var instructor = await CreateInstructorAsync();
        using var client = await CreateAuthorizedClientAsync(instructor.UserId);
        await CreateCourseAsync(client, categoryId, "Abc");

        // Act
        var percent = await (await client.GetAsync("/api/v1/managed-courses?q=%25")).Content.ReadFromJsonAsync<JsonElement>();
        var underscore = await (await client.GetAsync("/api/v1/managed-courses?q=A_c")).Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.Equal(0, percent.GetProperty("totalCount").GetInt32());
        Assert.Equal(0, underscore.GetProperty("totalCount").GetInt32());
    }

    [Theory]
    [InlineData("titleAsc", "A khóa", "B khóa")]
    [InlineData("titleDesc", "B khóa", "A khóa")]
    [InlineData("priceAsc", "B khóa", "A khóa")]
    [InlineData("priceDesc", "A khóa", "B khóa")]
    public async Task List_SortByColumn_OrdersRowsAsync(string sort, string first, string second)
    {
        // Arrange
        var categoryId = await CreateCategoryAsync("Lập trình");
        var instructor = await CreateInstructorAsync();
        using var client = await CreateAuthorizedClientAsync(instructor.UserId);
        (await client.PostAsJsonAsync("/api/v1/courses", new { categoryId, title = "A khóa", price = 900 })).EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync("/api/v1/courses", new { categoryId, title = "B khóa", price = 100 })).EnsureSuccessStatusCode();

        // Act
        var body = await (await client.GetAsync($"/api/v1/managed-courses?sort={sort}")).Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        var titles = body.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("title").GetString() ?? string.Empty).ToArray();
        Assert.Equal([first, second], titles);
    }

    [Theory]
    [InlineData("status=Archived")]
    [InlineData("sort=name")]
    public async Task List_UnknownStatusOrSort_ReturnsBadRequestAsync(string query)
    {
        // Arrange
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var response = await admin.GetAsync($"/api/v1/managed-courses?{query}");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task List_StudentOrGuest_IsRejectedAsync()
    {
        // Arrange
        using var student = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Student));
        using var guest = Host.CreateClient();

        // Act
        var studentResponse = await student.GetAsync("/api/v1/managed-courses");
        var guestResponse = await guest.GetAsync("/api/v1/managed-courses");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, studentResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, guestResponse.StatusCode);
    }

    [Fact]
    public async Task List_InvalidPageSize_ReturnsBadRequestAsync()
    {
        // Arrange
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var response = await admin.GetAsync("/api/v1/managed-courses?pageSize=500");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Get_OwnerInstructor_ReturnsCourseWithRejectionReasonAndThumbnailFieldAsync()
    {
        // Arrange
        var categoryId = await CreateCategoryAsync("Lập trình");
        var instructor = await CreateInstructorAsync();
        using var client = await CreateAuthorizedClientAsync(instructor.UserId);
        var courseId = await CreateCourseAsync(client, categoryId, "Khóa đọc lại");

        // Act
        var response = await client.GetAsync($"/api/v1/courses/{courseId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Khóa đọc lại", body.GetProperty("title").GetString());
        Assert.Equal(categoryId, body.GetProperty("categoryId").GetGuid());
        Assert.Equal("Draft", body.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("thumbnailUrl").ValueKind);
    }

    [Fact]
    public async Task Get_AdminOnInstructorCourse_ReturnsCourseAsync()
    {
        // Arrange
        var categoryId = await CreateCategoryAsync("Lập trình");
        var instructor = await CreateInstructorAsync();
        using var client = await CreateAuthorizedClientAsync(instructor.UserId);
        var courseId = await CreateCourseAsync(client, categoryId, "Khóa");
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));

        // Act
        var response = await admin.GetAsync($"/api/v1/courses/{courseId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Get_OtherInstructor_ReturnsForbiddenAsync()
    {
        // Arrange
        var categoryId = await CreateCategoryAsync("Lập trình");
        var owner = await CreateInstructorAsync();
        var other = await CreateInstructorAsync();
        using var ownerClient = await CreateAuthorizedClientAsync(owner.UserId);
        using var otherClient = await CreateAuthorizedClientAsync(other.UserId);
        var courseId = await CreateCourseAsync(ownerClient, categoryId, "Khóa");

        // Act
        var response = await otherClient.GetAsync($"/api/v1/courses/{courseId}");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Get_UnknownCourseOrGuest_ReturnsNotFoundOrUnauthorizedAsync()
    {
        // Arrange
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        using var guest = Host.CreateClient();

        // Act
        var unknown = await admin.GetAsync($"/api/v1/courses/{Guid.NewGuid()}");
        var guestResponse = await guest.GetAsync($"/api/v1/courses/{Guid.NewGuid()}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, guestResponse.StatusCode);
    }

    private static async Task<int> CountAsync(HttpClient client) =>
        (await (await client.GetAsync("/api/v1/managed-courses")).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("totalCount").GetInt32();

    private static async Task<Guid> CreateCourseAsync(HttpClient client, Guid categoryId, string title)
    {
        var response = await client.PostAsJsonAsync("/api/v1/courses", new { categoryId, title, price = 100000 });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("courseId").GetGuid();
    }

    private async Task<Guid> CreateCategoryAsync(string name)
    {
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        var response = await admin.PostAsJsonAsync("/api/v1/categories", new { name });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("categoryId").GetGuid();
    }

    private async Task<(Guid UserId, Guid ProfileId)> CreateInstructorAsync()
    {
        var userId = await Host.CreateUserAsync(RoleNames.Student);
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        var response = await admin.PostAsync($"/api/v1/users/{userId}/instructor-approval", content: null);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return (userId, body.GetProperty("instructorProfileId").GetGuid());
    }

    private async Task<HttpClient> CreateAuthorizedClientAsync(Guid userId)
    {
        var tokens = await Host.LoginAsync(userId);
        var client = Host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.GetProperty("access_token").GetString());
        return client;
    }
}
