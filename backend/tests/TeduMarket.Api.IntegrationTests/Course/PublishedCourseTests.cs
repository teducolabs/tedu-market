using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using TeduMarket.Api.IntegrationTests.Common;
using TeduMarket.Api.IntegrationTests.Identity;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Api.IntegrationTests.Course;

/// <summary>Luồng: Khách mở danh sách và Chi tiết khóa học, chỉ thấy khóa Đã đăng theo Bản đã duyệt gần nhất (T31, FR-01, FR-02, FR-18, FR-43) và tìm theo từ khóa (T32, FR-44).</summary>
[Trait("Category", "Integration")]
[Collection(PostgresTestGroup.Name)]
public sealed class PublishedCourseTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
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
    public async Task List_GuestWithCoursesInEveryStatus_ReturnsOnlyPublishedAsync()
    {
        // Arrange
        var published = await CreateCourseAsync("Đã đăng", 100, Lifecycle.Published);
        await CreateCourseAsync("Chưa đăng", 100, Lifecycle.Draft);
        await CreateCourseAsync("Chờ duyệt", 100, Lifecycle.Pending);
        await CreateCourseAsync("Bị từ chối", 100, Lifecycle.Rejected);
        using var guest = Host.CreateClient();

        // Act
        var page = await guest.GetFromJsonAsync<JsonElement>("/api/v1/courses");

        // Assert
        Assert.Equal([published.CourseId], ItemIds(page));
        Assert.Equal(1, page.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task List_FilterByCategory_ReturnsOnlyCoursesOfThatCategoryAsync()
    {
        // Arrange
        var inCategory = await CreateCourseAsync("Trong nhóm", 100, Lifecycle.Published);
        await CreateCourseAsync("Ngoài nhóm", 100, Lifecycle.Published);
        using var guest = Host.CreateClient();

        // Act
        var page = await guest.GetFromJsonAsync<JsonElement>($"/api/v1/courses?categoryId={inCategory.CategoryId}");

        // Assert
        Assert.Equal([inCategory.CourseId], ItemIds(page));
        Assert.Equal(1, page.GetProperty("totalCount").GetInt32());
    }

    [Theory]
    [InlineData("priceAsc", new[] { "Giá 100", "Giá 200", "Giá 300" })]
    [InlineData("priceDesc", new[] { "Giá 300", "Giá 200", "Giá 100" })]
    [InlineData("newest", new[] { "Giá 200", "Giá 300", "Giá 100" })]
    public async Task List_SortOrder_ReturnsCoursesInThatOrderAsync(string sort, string[] expectedTitles)
    {
        // Arrange
        await CreateCourseAsync("Giá 100", 100, Lifecycle.Published);
        await CreateCourseAsync("Giá 300", 300, Lifecycle.Published);
        await CreateCourseAsync("Giá 200", 200, Lifecycle.Published);
        using var guest = Host.CreateClient();

        // Act
        var page = await guest.GetFromJsonAsync<JsonElement>($"/api/v1/courses?sort={sort}");

        // Assert
        Assert.Equal(expectedTitles, page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("title").GetString()));
    }

    [Fact]
    public async Task List_SecondPage_ReturnsRemainingItemsAndTotalCountAsync()
    {
        // Arrange
        await CreateCourseAsync("Một", 1, Lifecycle.Published);
        await CreateCourseAsync("Hai", 2, Lifecycle.Published);
        await CreateCourseAsync("Ba", 3, Lifecycle.Published);
        using var guest = Host.CreateClient();

        // Act
        var page = await guest.GetFromJsonAsync<JsonElement>("/api/v1/courses?pageNumber=2&pageSize=2");

        // Assert
        Assert.Equal(["Một"], page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("title").GetString()));
        Assert.Equal(3, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, page.GetProperty("pageNumber").GetInt32());
    }

    [Theory]
    [InlineData("sort=random")]
    [InlineData("pageNumber=0")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=51")]
    public async Task List_InvalidQuery_ReturnsBadRequestAsync(string query)
    {
        // Arrange
        using var guest = Host.CreateClient();

        // Act
        var response = await guest.GetAsync($"/api/v1/courses?{query}");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("lap trinh")]
    [InlineData("Lập trình")]
    [InlineData("LAP TRINH")]
    [InlineData("lập trinh")]
    public async Task List_SearchWithOrWithoutDiacritics_MatchesAccentedTitleAsync(string searchText)
    {
        // Arrange
        var match = await CreateCourseAsync("Lập trình C# căn bản", 100, Lifecycle.Published);
        await CreateCourseAsync("Thiết kế đồ họa", 100, Lifecycle.Published);
        using var guest = Host.CreateClient();

        // Act
        var page = await guest.GetFromJsonAsync<JsonElement>($"/api/v1/courses?q={Uri.EscapeDataString(searchText)}");

        // Assert
        Assert.Equal([match.CourseId], ItemIds(page));
        Assert.Equal(1, page.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task List_SearchTextWithD_MatchesWordWithStrokedDAsync()
    {
        // Arrange
        var match = await CreateCourseAsync("Đồ họa", 100, Lifecycle.Published);
        await CreateCourseAsync("Lập trình", 100, Lifecycle.Published);
        using var guest = Host.CreateClient();

        // Act
        var page = await guest.GetFromJsonAsync<JsonElement>("/api/v1/courses?q=do%20hoa");

        // Assert
        Assert.Equal([match.CourseId], ItemIds(page));
    }

    [Fact]
    public async Task List_SearchMatchesDescriptionAndLessonTitleAsync()
    {
        // Arrange
        var byDescription = await CreateCourseAsync("Khóa A", 100, Lifecycle.Draft);
        (await byDescription.Owner.PutAsJsonAsync(
            $"/api/v1/courses/{byDescription.CourseId}",
            new { categoryId = byDescription.CategoryId, title = "Khóa A", description = "Giới thiệu về Kiến trúc phần mềm", price = 100 })).EnsureSuccessStatusCode();
        await AddLessonAsync(byDescription.Owner, byDescription.CourseId, "Bài 1");
        await SubmitAndApproveAsync(byDescription);
        var byLesson = await CreateCourseAsync("Khóa B", 100, Lifecycle.Draft);
        await AddLessonAsync(byLesson.Owner, byLesson.CourseId, "Cơ sở dữ liệu quan hệ");
        await SubmitAndApproveAsync(byLesson);
        using var guest = Host.CreateClient();

        // Act
        var descriptionPage = await guest.GetFromJsonAsync<JsonElement>("/api/v1/courses?q=kien%20truc");
        var lessonPage = await guest.GetFromJsonAsync<JsonElement>("/api/v1/courses?q=co%20so%20du%20lieu");

        // Assert
        Assert.Equal([byDescription.CourseId], ItemIds(descriptionPage));
        Assert.Equal([byLesson.CourseId], ItemIds(lessonPage));
    }

    [Fact]
    public async Task List_SearchWithCategoryFilterAndPaging_AppliesAllTogetherAsync()
    {
        // Arrange
        var inCategory = await CreateCourseAsync("Lập trình web", 100, Lifecycle.Published);
        await CreateCourseAsync("Lập trình mobile", 100, Lifecycle.Published);
        using var guest = Host.CreateClient();

        // Act
        var filtered = await guest.GetFromJsonAsync<JsonElement>($"/api/v1/courses?q=lap%20trinh&categoryId={inCategory.CategoryId}");
        var secondPage = await guest.GetFromJsonAsync<JsonElement>("/api/v1/courses?q=lap%20trinh&pageNumber=2&pageSize=1");

        // Assert
        Assert.Equal([inCategory.CourseId], ItemIds(filtered));
        Assert.Equal(2, secondPage.GetProperty("totalCount").GetInt32());
        Assert.Single(ItemIds(secondPage));
    }

    [Fact]
    public async Task List_SearchOnUnpublishedAndNoMatch_ReturnsEmptyAsync()
    {
        // Arrange
        await CreateCourseAsync("Lập trình nháp", 100, Lifecycle.Draft);
        await CreateCourseAsync("Lập trình chờ", 100, Lifecycle.Pending);
        await CreateCourseAsync("Lập trình đã đăng", 100, Lifecycle.Published);
        using var guest = Host.CreateClient();

        // Act
        var noMatch = await guest.GetFromJsonAsync<JsonElement>("/api/v1/courses?q=khong%20co%20khoa%20nay");
        var unpublishedOnly = await guest.GetFromJsonAsync<JsonElement>("/api/v1/courses?q=nhap");

        // Assert
        Assert.Empty(ItemIds(noMatch));
        Assert.Empty(ItemIds(unpublishedOnly));
        Assert.Equal(0, noMatch.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task List_SearchAfterAdminEdit_FindsNewTitleAndNotOldAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Tên cũ", 100, Lifecycle.Published);
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        (await admin.PutAsJsonAsync($"/api/v1/courses/{course.CourseId}", new { categoryId = course.CategoryId, title = "Tên mới", price = 100 })).EnsureSuccessStatusCode();
        using var guest = Host.CreateClient();

        // Act
        var byNew = await guest.GetFromJsonAsync<JsonElement>("/api/v1/courses?q=ten%20moi");
        var byOld = await guest.GetFromJsonAsync<JsonElement>("/api/v1/courses?q=ten%20cu");

        // Assert
        Assert.Equal([course.CourseId], ItemIds(byNew));
        Assert.Empty(ItemIds(byOld));
    }

    [Theory]
    [InlineData("'; DROP TABLE courses; --")]
    [InlineData("\" OR 1=1 --")]
    [InlineData("a' OR '1'='1")]
    [InlineData("lap & | ! ( ) : * <-> trinh")]
    [InlineData("\"unterminated quote")]
    [InlineData("-")]
    [InlineData("%_\\")]
    public async Task List_SearchWithSqlOrTsQuerySyntax_ReturnsOkAndKeepsDataAsync(string searchText)
    {
        // Arrange
        var course = await CreateCourseAsync("Lập trình", 100, Lifecycle.Published);
        using var guest = Host.CreateClient();

        // Act
        var response = await guest.GetAsync($"/api/v1/courses?q={Uri.EscapeDataString(searchText)}");
        var all = await guest.GetFromJsonAsync<JsonElement>("/api/v1/courses");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal([course.CourseId], ItemIds(all));
    }

    [Theory]
    [InlineData("lap")]
    [InlineData("lap tri")]
    [InlineData("LẬP TR")]
    public async Task List_SearchPrefix_MatchesWordStartAsync(string searchText)
    {
        // Arrange
        var match = await CreateCourseAsync("Lập trình C# căn bản", 100, Lifecycle.Published);
        await CreateCourseAsync("Thiết kế đồ họa", 100, Lifecycle.Published);
        using var guest = Host.CreateClient();

        // Act
        var page = await guest.GetFromJsonAsync<JsonElement>($"/api/v1/courses?q={Uri.EscapeDataString(searchText)}");

        // Assert
        Assert.Equal([match.CourseId], ItemIds(page));
    }

    [Fact]
    public async Task List_SearchPrefixInMiddleOfWord_DoesNotMatchAsync()
    {
        // Arrange
        await CreateCourseAsync("Lập trình", 100, Lifecycle.Published);
        using var guest = Host.CreateClient();

        // Act
        var page = await guest.GetFromJsonAsync<JsonElement>("/api/v1/courses?q=rinh");

        // Assert
        Assert.Empty(ItemIds(page));
    }

    [Theory]
    [InlineData("")]
    [InlineData("&sort=relevance")]
    public async Task List_SearchDefaultOrRelevanceSort_PutsBetterMatchBeforeNewerCourseAsync(string sortQuery)
    {
        // Arrange
        var better = await CreateCourseAsync("Python Python nâng cao Python", 100, Lifecycle.Published);
        var newer = await CreateCourseAsync("Python căn bản", 100, Lifecycle.Published);
        using var guest = Host.CreateClient();

        // Act
        var page = await guest.GetFromJsonAsync<JsonElement>($"/api/v1/courses?q=python{sortQuery}");

        // Assert
        Assert.Equal([better.CourseId, newer.CourseId], ItemIds(page));
    }

    [Fact]
    public async Task List_SearchWithNewestSort_KeepsNewestFirstAsync()
    {
        // Arrange
        await CreateCourseAsync("Python Python nâng cao Python", 100, Lifecycle.Published);
        var newer = await CreateCourseAsync("Python căn bản", 100, Lifecycle.Published);
        using var guest = Host.CreateClient();

        // Act
        var page = await guest.GetFromJsonAsync<JsonElement>("/api/v1/courses?q=python&sort=newest");

        // Assert
        Assert.Equal(newer.CourseId, ItemIds(page)[0]);
    }

    [Fact]
    public async Task List_RelevanceSortWithoutSearchText_ReturnsNewestFirstAsync()
    {
        // Arrange
        await CreateCourseAsync("Cũ", 100, Lifecycle.Published);
        var newer = await CreateCourseAsync("Mới", 100, Lifecycle.Published);
        using var guest = Host.CreateClient();

        // Act
        var page = await guest.GetFromJsonAsync<JsonElement>("/api/v1/courses?sort=relevance");

        // Assert
        Assert.Equal(newer.CourseId, ItemIds(page)[0]);
    }

    [Fact]
    public async Task List_SearchTextWithoutAnyWord_ReturnsEmptyAsync()
    {
        // Arrange
        await CreateCourseAsync("Lập trình", 100, Lifecycle.Published);
        using var guest = Host.CreateClient();

        // Act
        var page = await guest.GetFromJsonAsync<JsonElement>("/api/v1/courses?q=!!!");

        // Assert
        Assert.Empty(ItemIds(page));
        Assert.Equal(0, page.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task List_SearchTextTooLong_ReturnsBadRequestAsync()
    {
        // Arrange
        using var guest = Host.CreateClient();

        // Act
        var response = await guest.GetAsync($"/api/v1/courses?q={new string('a', 201)}");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task List_InstructorEditsPublishedCourse_CourseLeavesListAfterCacheWarmAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa mẫu", 100, Lifecycle.Published);
        using var guest = Host.CreateClient();
        Assert.Equal([course.CourseId], ItemIds(await guest.GetFromJsonAsync<JsonElement>("/api/v1/courses")));

        // Act
        (await course.Owner.PutAsJsonAsync($"/api/v1/courses/{course.CourseId}", new { categoryId = course.CategoryId, title = "Sửa", price = 1 })).EnsureSuccessStatusCode();
        var page = await guest.GetFromJsonAsync<JsonElement>("/api/v1/courses");

        // Assert
        Assert.Empty(ItemIds(page));
        Assert.Equal(0, page.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task List_PublishedCourse_ReturnsApprovedContentAndInstructorDisplayNameAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa mẫu", 100, Lifecycle.Published);
        (await course.Owner.PutAsJsonAsync($"/api/v1/instructor-profiles/{course.ProfileId}", new { displayName = "Cô Lan" })).EnsureSuccessStatusCode();
        using var guest = Host.CreateClient();

        // Act
        var page = await guest.GetFromJsonAsync<JsonElement>("/api/v1/courses");

        // Assert
        var item = page.GetProperty("items")[0];
        Assert.Equal(course.Slug, item.GetProperty("slug").GetString());
        Assert.Equal(100m, item.GetProperty("price").GetDecimal());
        Assert.Equal(course.CategoryId, item.GetProperty("categoryId").GetGuid());
        Assert.StartsWith("Lập trình", item.GetProperty("categoryName").GetString(), StringComparison.Ordinal);
        Assert.Equal("Cô Lan", item.GetProperty("instructorDisplayName").GetString());
    }

    [Fact]
    public async Task Detail_PublishedCourse_ReturnsLessonsWithPreviewFlagAndInstructorAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa mẫu", 100, Lifecycle.Draft);
        var previewLessonId = await AddLessonAsync(course.Owner, course.CourseId, "Xem thử");
        await AddLessonAsync(course.Owner, course.CourseId, "Bài thường");
        (await course.Owner.PutAsJsonAsync($"/api/v1/courses/{course.CourseId}/lessons/{previewLessonId}/preview", new { isPreview = true })).EnsureSuccessStatusCode();
        (await course.Owner.PutAsJsonAsync($"/api/v1/instructor-profiles/{course.ProfileId}", new { displayName = "Cô Lan", biography = "Giới thiệu", avatarUrl = "https://example.com/a.png" })).EnsureSuccessStatusCode();
        await SubmitAndApproveAsync(course);
        using var guest = Host.CreateClient();

        // Act
        var detail = await guest.GetFromJsonAsync<JsonElement>($"/api/v1/courses/{course.Slug}");

        // Assert
        Assert.Equal(course.CourseId, detail.GetProperty("courseId").GetGuid());
        Assert.Equal(["Xem thử", "Bài thường"], detail.GetProperty("lessons").EnumerateArray().Select(lesson => lesson.GetProperty("lessonTitle").GetString()));
        Assert.Equal([true, false], detail.GetProperty("lessons").EnumerateArray().Select(lesson => lesson.GetProperty("isPreview").GetBoolean()));
        var instructor = detail.GetProperty("instructor");
        Assert.Equal(course.ProfileId, instructor.GetProperty("instructorProfileId").GetGuid());
        Assert.Equal("Cô Lan", instructor.GetProperty("displayName").GetString());
        Assert.Equal("Giới thiệu", instructor.GetProperty("biography").GetString());
        Assert.Equal("https://example.com/a.png", instructor.GetProperty("avatarUrl").GetString());
    }

    [Fact]
    public async Task Detail_InstructorProfileUpdated_ListAndDetailShowNewProfileAfterCacheWarmAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa mẫu", 100, Lifecycle.Published);
        using var guest = Host.CreateClient();
        await guest.GetAsync("/api/v1/courses");
        await guest.GetAsync($"/api/v1/courses/{course.Slug}");

        // Act
        (await course.Owner.PutAsJsonAsync($"/api/v1/instructor-profiles/{course.ProfileId}", new { displayName = "Tên mới", biography = "Giới thiệu mới" })).EnsureSuccessStatusCode();
        var list = await guest.GetFromJsonAsync<JsonElement>("/api/v1/courses");
        var detail = await guest.GetFromJsonAsync<JsonElement>($"/api/v1/courses/{course.Slug}");

        // Assert
        Assert.Equal("Tên mới", list.GetProperty("items")[0].GetProperty("instructorDisplayName").GetString());
        Assert.Equal("Tên mới", detail.GetProperty("instructor").GetProperty("displayName").GetString());
        Assert.Equal("Giới thiệu mới", detail.GetProperty("instructor").GetProperty("biography").GetString());
    }

    [Fact]
    public async Task Detail_InstructorEditsPublishedCourse_ReturnsNotFoundAfterCacheWarmAsync()
    {
        // Arrange
        var course = await CreateCourseAsync("Khóa mẫu", 100, Lifecycle.Published);
        using var guest = Host.CreateClient();
        (await guest.GetAsync($"/api/v1/courses/{course.Slug}")).EnsureSuccessStatusCode();
        (await course.Owner.PutAsJsonAsync($"/api/v1/courses/{course.CourseId}", new { categoryId = course.CategoryId, title = "Sửa", price = 1 })).EnsureSuccessStatusCode();

        // Act
        var response = await guest.GetAsync($"/api/v1/courses/{course.Slug}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData(Lifecycle.Draft)]
    [InlineData(Lifecycle.Pending)]
    [InlineData(Lifecycle.Rejected)]
    public async Task Detail_CourseNotPublished_ReturnsNotFoundAsync(Lifecycle lifecycle)
    {
        // Arrange
        var course = await CreateCourseAsync("Chưa công khai", 100, lifecycle);
        using var guest = Host.CreateClient();

        // Act
        var response = await guest.GetAsync($"/api/v1/courses/{course.Slug}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Detail_UnknownSlug_ReturnsNotFoundAsync()
    {
        // Arrange
        using var guest = Host.CreateClient();

        // Act
        var response = await guest.GetAsync("/api/v1/courses/khong-co-khoa-nay");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    public enum Lifecycle
    {
        Draft,
        Pending,
        Rejected,
        Published,
    }

    private static List<Guid> ItemIds(JsonElement page) =>
        page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("courseId").GetGuid()).ToList();

    private async Task SubmitAndApproveAsync(CourseFixture course)
    {
        (await course.Owner.PostAsync($"/api/v1/courses/{course.CourseId}/submission", content: null)).EnsureSuccessStatusCode();
        using var admin = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        (await admin.PostAsync($"/api/v1/courses/{course.CourseId}/approval", content: null)).EnsureSuccessStatusCode();
    }

    private async Task<CourseFixture> CreateCourseAsync(string title, decimal price, Lifecycle lifecycle)
    {
        var userId = await Host.CreateUserAsync(RoleNames.Student);
        using var approver = await CreateAuthorizedClientAsync(await Host.CreateUserAsync(RoleNames.Admin));
        var approval = await approver.PostAsync($"/api/v1/users/{userId}/instructor-approval", content: null);
        var profileId = (await approval.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("instructorProfileId").GetGuid();
        var owner = await CreateAuthorizedClientAsync(userId);
        var categoryResponse = await approver.PostAsJsonAsync("/api/v1/categories", new { name = $"Lập trình {Guid.NewGuid():N}" });
        var categoryId = (await categoryResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("categoryId").GetGuid();
        var response = await owner.PostAsJsonAsync("/api/v1/courses", new { categoryId, title, price });
        response.EnsureSuccessStatusCode();
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        var course = new CourseFixture(owner, created.GetProperty("courseId").GetGuid(), categoryId, profileId, created.GetProperty("slug").GetString()!);
        if (lifecycle == Lifecycle.Draft)
        {
            return course;
        }

        await AddLessonAsync(owner, course.CourseId, "Bài 1");
        if (lifecycle == Lifecycle.Published)
        {
            await SubmitAndApproveAsync(course);
            return course;
        }

        (await owner.PostAsync($"/api/v1/courses/{course.CourseId}/submission", content: null)).EnsureSuccessStatusCode();
        if (lifecycle == Lifecycle.Rejected)
        {
            (await approver.PostAsJsonAsync($"/api/v1/courses/{course.CourseId}/rejection", new { rejectionReason = "Chưa đạt" })).EnsureSuccessStatusCode();
        }

        return course;
    }

    private static async Task<Guid> AddLessonAsync(HttpClient client, Guid courseId, string lessonTitle)
    {
        var response = await client.PostAsJsonAsync($"/api/v1/courses/{courseId}/lessons", new { lessonTitle });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("lessonId").GetGuid();
    }

    private async Task<HttpClient> CreateAuthorizedClientAsync(Guid userId)
    {
        var tokens = await Host.LoginAsync(userId);
        var client = Host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.GetProperty("access_token").GetString());
        return client;
    }

    private sealed record CourseFixture(HttpClient Owner, Guid CourseId, Guid CategoryId, Guid ProfileId, string Slug);
}
