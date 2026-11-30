using Microsoft.Extensions.Time.Testing;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Course;
using TeduMarket.Application.Course.Queries.ListCourseRejections;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Tests.Course;

[Trait("Category", "Unit")]
public sealed class ListCourseRejectionsQueryHandlerTests
{
    private readonly LessonScenario _scenario = new();

    private sealed class FakeRejectionReader(IReadOnlyList<CourseRejectionDto> items) : ICourseRejectionReader
    {
        public Task<IReadOnlyList<CourseRejectionDto>> ListByCourseAsync(Guid courseId, CancellationToken cancellationToken) => Task.FromResult(items);
    }

    private ListCourseRejectionsQueryHandler CreateHandler(string role, bool owner, IReadOnlyList<CourseRejectionDto>? items = null) =>
        new(new FakeCategoryCurrentUser(role), _scenario.ProfileReaderFor(owner), _scenario.Courses, new FakeRejectionReader(items ?? []));

    [Fact]
    public async Task Handle_OwnerInstructor_ReturnsRejectionsAsync()
    {
        // Arrange
        var item = new CourseRejectionDto(Guid.NewGuid(), _scenario.Course.CourseId, "Lý do", Guid.NewGuid(), new FakeTimeProvider().GetUtcNow());
        var handler = CreateHandler(RoleNames.Instructor, owner: true, [item]);

        // Act
        var result = await handler.Handle(new ListCourseRejectionsQuery(_scenario.Course.CourseId), CancellationToken.None);

        // Assert
        Assert.Equal([item], result);
    }

    [Fact]
    public async Task Handle_InstructorOfOtherCourse_ThrowsForbiddenAsync()
    {
        // Arrange
        var handler = CreateHandler(RoleNames.Instructor, owner: false);

        // Act
        var act = async () => await handler.Handle(new ListCourseRejectionsQuery(_scenario.Course.CourseId), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(act);
    }
}
