using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Common.Paging;
using TeduMarket.Application.Course;
using TeduMarket.Application.Course.Queries.GetCourse;
using TeduMarket.Application.Course.Queries.ListManagedCourses;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Tests.Course;

[Trait("Category", "Unit")]
public sealed class ManagedCourseQueryTests
{
    private readonly LessonScenario _scenario = new();

    private sealed class FakeManagedCourseReader : IManagedCourseReader
    {
        public (Guid? InstructorProfileId, string? Status, string? SearchText, string Sort, int PageNumber, int PageSize)? Call { get; private set; }

        public Task<PagedResult<ManagedCourseSummaryDto>> ListAsync(Guid? instructorProfileId, string? status, string? searchText, string sort, int pageNumber, int pageSize, CancellationToken cancellationToken)
        {
            Call = (instructorProfileId, status, searchText, sort, pageNumber, pageSize);
            return Task.FromResult(new PagedResult<ManagedCourseSummaryDto>([], pageNumber, pageSize, 0));
        }
    }

    [Fact]
    public async Task Handle_ListAsAdmin_ReadsEveryCourseAsync()
    {
        // Arrange
        var reader = new FakeManagedCourseReader();
        var handler = new ListManagedCoursesQueryHandler(new FakeCategoryCurrentUser(RoleNames.Admin), _scenario.ProfileReaderFor(owner: true), reader);

        // Act
        await handler.Handle(new ListManagedCoursesQuery(2, 10), CancellationToken.None);

        // Assert
        Assert.Equal((null, null, null, ManagedCourseSorts.Newest, 2, 10), reader.Call);
    }

    [Fact]
    public async Task Handle_ListAsInstructor_ReadsOnlyOwnProfileCoursesAsync()
    {
        // Arrange
        var reader = new FakeManagedCourseReader();
        var handler = new ListManagedCoursesQueryHandler(new FakeCategoryCurrentUser(RoleNames.Instructor), _scenario.ProfileReaderFor(owner: true), reader);

        // Act
        await handler.Handle(new ListManagedCoursesQuery(), CancellationToken.None);

        // Assert
        Assert.Equal((_scenario.OwnerProfile.InstructorProfileId, null, null, ManagedCourseSorts.Newest, 1, ListManagedCoursesQuery.DefaultPageSize), reader.Call);
    }

    [Fact]
    public async Task Handle_ListAsInstructorWithoutProfile_ReturnsEmptyWithoutReadingAsync()
    {
        // Arrange
        var reader = new FakeManagedCourseReader();
        var handler = new ListManagedCoursesQueryHandler(
            new FakeCategoryCurrentUser(RoleNames.Instructor), new FakeCourseProfileReader(null, null), reader);

        // Act
        var result = await handler.Handle(new ListManagedCoursesQuery(), CancellationToken.None);

        // Assert
        Assert.Null(reader.Call);
        Assert.Empty(result.Items);
        Assert.Equal(0, result.TotalCount);
    }

    [Theory]
    [InlineData(null, null, null, null)]
    [InlineData("", "   ", null, null)]
    [InlineData("Draft", "  C#  ", "Draft", "C#")]
    public async Task Handle_ListWithFilters_PassesTrimmedValuesAndDropsBlanksAsync(string? status, string? searchText, string? expectedStatus, string? expectedSearch)
    {
        // Arrange
        var reader = new FakeManagedCourseReader();
        var handler = new ListManagedCoursesQueryHandler(new FakeCategoryCurrentUser(RoleNames.Admin), _scenario.ProfileReaderFor(owner: true), reader);

        // Act
        await handler.Handle(new ListManagedCoursesQuery(1, 20, status, searchText, ManagedCourseSorts.PriceDescending), CancellationToken.None);

        // Assert
        Assert.Equal((null, expectedStatus, expectedSearch, ManagedCourseSorts.PriceDescending, 1, 20), reader.Call);
    }

    [Theory]
    [InlineData("Draft", "newest", true)]
    [InlineData("PendingApproval", "titleAsc", true)]
    [InlineData(null, "updatedDesc", true)]
    [InlineData("draft", "newest", false)]
    [InlineData("Archived", "newest", false)]
    [InlineData(null, "name", false)]
    public void Validate_StatusAndSort_AcceptsOnlyKnownValues(string? status, string sort, bool expected)
    {
        // Arrange
        var validator = new ListManagedCoursesQueryValidator();

        // Act
        var result = validator.Validate(new ListManagedCoursesQuery(1, 20, status, null, sort));

        // Assert
        Assert.Equal(expected, result.IsValid);
    }

    [Fact]
    public void Validate_SearchTextOver200Characters_IsRejected()
    {
        // Arrange
        var validator = new ListManagedCoursesQueryValidator();

        // Act
        var result = validator.Validate(new ListManagedCoursesQuery(1, 20, null, new string('a', 201)));

        // Assert
        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task Handle_ListAsStudent_ThrowsForbiddenAsync()
    {
        // Arrange
        var handler = new ListManagedCoursesQueryHandler(
            new FakeCategoryCurrentUser(RoleNames.Student), _scenario.ProfileReaderFor(owner: true), new FakeManagedCourseReader());

        // Act
        var act = async () => await handler.Handle(new ListManagedCoursesQuery(), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(act);
    }

    [Theory]
    [InlineData(0, 20, false)]
    [InlineData(1, 0, false)]
    [InlineData(1, 51, false)]
    [InlineData(1, 50, true)]
    [InlineData(3, 1, true)]
    public void Validate_PageArguments_AcceptsOnlyPositiveNumberAndBoundedSize(int pageNumber, int pageSize, bool expected)
    {
        // Arrange
        var validator = new ListManagedCoursesQueryValidator();

        // Act
        var result = validator.Validate(new ListManagedCoursesQuery(pageNumber, pageSize));

        // Assert
        Assert.Equal(expected, result.IsValid);
    }

    private GetCourseQueryHandler CreateGetHandler(string role, bool owner) =>
        new(new FakeCategoryCurrentUser(role), _scenario.ProfileReaderFor(owner), _scenario.Courses, new FakeThumbnailStorage());

    [Fact]
    public async Task Handle_GetOwnCourse_ReturnsDtoAsync()
    {
        // Arrange
        var handler = CreateGetHandler(RoleNames.Instructor, owner: true);

        // Act
        var dto = await handler.Handle(new GetCourseQuery(_scenario.Course.CourseId), CancellationToken.None);

        // Assert
        Assert.Equal(_scenario.Course.CourseId, dto.CourseId);
        Assert.Equal("Draft", dto.Status);
    }

    [Fact]
    public async Task Handle_GetCourseOfOtherInstructor_ThrowsForbiddenAsync()
    {
        // Arrange
        var handler = CreateGetHandler(RoleNames.Instructor, owner: false);

        // Act
        var act = async () => await handler.Handle(new GetCourseQuery(_scenario.Course.CourseId), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(act);
    }

    [Fact]
    public async Task Handle_GetCourseAsAdmin_ReturnsAnyCourseAsync()
    {
        // Arrange
        var handler = CreateGetHandler(RoleNames.Admin, owner: false);

        // Act
        var dto = await handler.Handle(new GetCourseQuery(_scenario.Course.CourseId), CancellationToken.None);

        // Assert
        Assert.Equal(_scenario.Course.CourseId, dto.CourseId);
    }
}
