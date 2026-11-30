using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Common.Paging;
using TeduMarket.Application.Course;
using TeduMarket.Application.Course.Queries.GetPublishedCourse;
using TeduMarket.Application.Course.Queries.ListPublishedCourses;

namespace TeduMarket.Application.Tests.Course;

[Trait("Category", "Unit")]
public sealed class PublishedCourseQueryTests
{
    private sealed class FakePublishedCourseReader(PublishedCourseDetailDto? detail = null) : IPublishedCourseReader
    {
        public (Guid? CategoryId, string? SearchQuery, string Sort, int PageNumber, int PageSize)? ListCall { get; private set; }

        public Task<PagedResult<PublishedCourseSummaryDto>> ListAsync(Guid? categoryId, string? searchQuery, string sort, int pageNumber, int pageSize, CancellationToken cancellationToken)
        {
            ListCall = (categoryId, searchQuery, sort, pageNumber, pageSize);
            return Task.FromResult(new PagedResult<PublishedCourseSummaryDto>([], pageNumber, pageSize, 0));
        }

        public Task<PublishedCourseDetailDto?> FindBySlugAsync(string slug, CancellationToken cancellationToken) => Task.FromResult(detail);
    }

    [Fact]
    public async Task Handle_ListQuery_PassesFilterSortAndPagingToReaderAsync()
    {
        // Arrange
        var categoryId = Guid.NewGuid();
        var reader = new FakePublishedCourseReader();
        var handler = new ListPublishedCoursesQueryHandler(reader);

        // Act
        var result = await handler.Handle(new ListPublishedCoursesQuery(categoryId, PublishedCourseSorts.PriceAscending, 2, 5, "lap trinh"), CancellationToken.None);

        // Assert
        Assert.Equal((categoryId, "lap:* & trinh:*", PublishedCourseSorts.PriceAscending, 2, 5), reader.ListCall);
        Assert.Equal(2, result.PageNumber);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData("  lap trinh ", "lap:* & trinh:*")]
    [InlineData("!!! --", "")]
    public async Task Handle_ListQuery_ConvertsSearchTextToPrefixQueryBeforeCallingReaderAsync(string? searchText, string? expected)
    {
        // Arrange
        var reader = new FakePublishedCourseReader();
        var handler = new ListPublishedCoursesQueryHandler(reader);

        // Act
        await handler.Handle(new ListPublishedCoursesQuery(null, PublishedCourseSorts.Newest, 1, 12, searchText), CancellationToken.None);

        // Assert
        Assert.Equal(expected, reader.ListCall!.Value.SearchQuery);
    }

    [Fact]
    public async Task Handle_CourseFound_ReturnsDetailAsync()
    {
        // Arrange
        var detail = new PublishedCourseDetailDto(
            Guid.NewGuid(), "Tiêu đề", "tieu-de", null, 1m, null, Guid.NewGuid(), "Lập trình",
            new PublishedCourseInstructorDto(Guid.NewGuid(), "Tên", null, null), []);
        var handler = new GetPublishedCourseQueryHandler(new FakePublishedCourseReader(detail));

        // Act
        var result = await handler.Handle(new GetPublishedCourseQuery("tieu-de"), CancellationToken.None);

        // Assert
        Assert.Same(detail, result);
    }

    [Fact]
    public async Task Handle_CourseNotFound_ThrowsNotFoundAsync()
    {
        // Arrange
        var handler = new GetPublishedCourseQueryHandler(new FakePublishedCourseReader());

        // Act
        var act = async () => await handler.Handle(new GetPublishedCourseQuery("khong-co"), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);
    }

    [Fact]
    public void Validate_DefaultQuery_Passes()
    {
        // Act
        var result = new ListPublishedCoursesQueryValidator().Validate(new ListPublishedCoursesQuery(null));

        // Assert
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_RelevanceSort_Passes()
    {
        // Act
        var result = new ListPublishedCoursesQueryValidator().Validate(new ListPublishedCoursesQuery(null, PublishedCourseSorts.Relevance, 1, 12, "lap"));

        // Assert
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_UnknownSort_FailsOnSort()
    {
        // Act
        var result = new ListPublishedCoursesQueryValidator().Validate(new ListPublishedCoursesQuery(null, "random"));

        // Assert
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(ListPublishedCoursesQuery.Sort));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_PageNumberBelowOne_FailsOnPageNumber(int pageNumber)
    {
        // Act
        var result = new ListPublishedCoursesQueryValidator().Validate(new ListPublishedCoursesQuery(null, PublishedCourseSorts.Newest, pageNumber));

        // Assert
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(ListPublishedCoursesQuery.PageNumber));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(ListPublishedCoursesQuery.MaxPageSize + 1)]
    public void Validate_PageSizeOutOfRange_FailsOnPageSize(int pageSize)
    {
        // Act
        var result = new ListPublishedCoursesQueryValidator().Validate(new ListPublishedCoursesQuery(null, PublishedCourseSorts.Newest, 1, pageSize));

        // Assert
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(ListPublishedCoursesQuery.PageSize));
    }

    [Fact]
    public void Validate_SearchTextAtMaxLength_Passes()
    {
        // Act
        var result = new ListPublishedCoursesQueryValidator().Validate(
            new ListPublishedCoursesQuery(null, PublishedCourseSorts.Newest, 1, 12, new string('a', ListPublishedCoursesQuery.MaxSearchTextLength)));

        // Assert
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_SearchTextTooLong_FailsOnSearchText()
    {
        // Act
        var result = new ListPublishedCoursesQueryValidator().Validate(
            new ListPublishedCoursesQuery(null, PublishedCourseSorts.Newest, 1, 12, new string('a', ListPublishedCoursesQuery.MaxSearchTextLength + 1)));

        // Assert
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(ListPublishedCoursesQuery.SearchText));
    }
}
