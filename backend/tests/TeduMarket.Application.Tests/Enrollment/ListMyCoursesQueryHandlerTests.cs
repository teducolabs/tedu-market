using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Enrollment;
using TeduMarket.Application.Enrollment.Queries.ListMyCourses;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Tests.Enrollment;

[Trait("Category", "Unit")]
public sealed class ListMyCoursesQueryHandlerTests
{
    [Fact]
    public async Task Handle_SignedInStudent_ListsOnlyOwnCoursesAsync()
    {
        // Arrange
        var user = new FakeSignedInUser(Guid.NewGuid());
        var course = new MyCourseDto(Guid.NewGuid(), "Khóa A", "khoa-a", null, "Cô Lan", DateTimeOffset.UnixEpoch);
        var reader = new FakeEnrollmentReader([course]);
        var handler = new ListMyCoursesQueryHandler(user, reader);

        // Act
        var result = await handler.Handle(new ListMyCoursesQuery(), CancellationToken.None);

        // Assert
        Assert.Equal([course], result);
        Assert.Equal(user.UserId, reader.ListedStudentId);
    }

    [Fact]
    public async Task Handle_Guest_ThrowsForbiddenAndDoesNotReadAsync()
    {
        // Arrange
        var reader = new FakeEnrollmentReader();
        var handler = new ListMyCoursesQueryHandler(new FakeSignedInUser(null), reader);

        // Act
        async Task Act() => await handler.Handle(new ListMyCoursesQuery(), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(Act);
        Assert.Null(reader.ListedStudentId);
    }

    private sealed class FakeSignedInUser(Guid? userId) : ICurrentUser
    {
        public Guid? UserId { get; } = userId;

        public bool IsInRole(string roleName) => roleName == RoleNames.Student;
    }
}
