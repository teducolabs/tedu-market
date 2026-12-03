using Microsoft.Extensions.Time.Testing;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Course.Commands.DeleteCourse;
using TeduMarket.Application.Enrollment;
using TeduMarket.Application.Instructor;
using TeduMarket.Application.Order;
using TeduMarket.Application.Tests.Enrollment;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Identity;
using CourseAggregate = TeduMarket.Domain.Course.Course;

namespace TeduMarket.Application.Tests.Course;

[Trait("Category", "Unit")]
public sealed class DeleteCourseCommandHandlerTests
{
    private readonly FakeCategoryUnitOfWork _unitOfWork = new();
    private readonly InstructorProfileDto _ownerProfile = new(Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, 70);
    private readonly CourseAggregate _course;

    public DeleteCourseCommandHandlerTests() =>
        _course = CourseAggregate.Create(_ownerProfile.InstructorProfileId, Guid.NewGuid(), "Xóa tôi", "xoa-toi", null, 1m, new FakeTimeProvider().GetUtcNow());

    private DeleteCourseCommandHandler CreateHandler(string role, FakeCourseRepository courses, InstructorProfileDto? byUserId = null, IEnrollmentReader? enrollments = null, IOrderReader? orders = null) =>
        new(new FakeCategoryCurrentUser(role), new FakeCourseProfileReader(null, byUserId), courses, enrollments ?? new FakeEnrollmentReader(), orders ?? new FakeOrderReader(), _unitOfWork);

    [Fact]
    public async Task Handle_OwnerInstructor_RemovesCourseAndSavesOnceAsync()
    {
        // Arrange
        var courses = new FakeCourseRepository(_course);
        var handler = CreateHandler(RoleNames.Instructor, courses, _ownerProfile);

        // Act
        await handler.Handle(new DeleteCourseCommand(_course.CourseId), CancellationToken.None);

        // Assert
        Assert.Same(_course, Assert.Single(courses.Removed));
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_AdminOnAnyCourse_RemovesCourseAsync()
    {
        // Arrange
        var courses = new FakeCourseRepository(_course);
        var handler = CreateHandler(RoleNames.Admin, courses);

        // Act
        await handler.Handle(new DeleteCourseCommand(_course.CourseId), CancellationToken.None);

        // Assert
        Assert.Same(_course, Assert.Single(courses.Removed));
    }

    [Fact]
    public async Task Handle_InstructorOfOtherCourse_ThrowsForbiddenWithoutRemovingAsync()
    {
        // Arrange
        var courses = new FakeCourseRepository(_course);
        var other = new InstructorProfileDto(Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, 70);
        var handler = CreateHandler(RoleNames.Instructor, courses, other);

        // Act
        var act = async () => await handler.Handle(new DeleteCourseCommand(_course.CourseId), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(act);
        Assert.Empty(courses.Removed);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_StudentRole_ThrowsForbiddenAsync()
    {
        // Arrange
        var courses = new FakeCourseRepository(_course);
        var handler = CreateHandler(RoleNames.Student, courses, _ownerProfile);

        // Act
        var act = async () => await handler.Handle(new DeleteCourseCommand(_course.CourseId), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(act);
        Assert.Empty(courses.Removed);
    }

    [Fact]
    public async Task Handle_UnknownCourse_ThrowsNotFoundAsync()
    {
        // Arrange
        var handler = CreateHandler(RoleNames.Admin, new FakeCourseRepository());

        // Act
        var act = async () => await handler.Handle(new DeleteCourseCommand(Guid.NewGuid()), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_CourseHasEnrollment_ThrowsDomainExceptionAndKeepsCourseAsync()
    {
        // Arrange
        var courses = new FakeCourseRepository(_course);
        var enrollments = new FakeEnrollmentReader { CoursesWithEnrollment = { _course.CourseId } };
        var handler = CreateHandler(RoleNames.Admin, courses, enrollments: enrollments);

        // Act
        async Task Act() => await handler.Handle(new DeleteCourseCommand(_course.CourseId), CancellationToken.None);

        // Assert
        var exception = await Assert.ThrowsAsync<DomainException>(Act);
        Assert.Equal("COURSE_HAS_ENROLLMENT", exception.ErrorCode);
        Assert.Empty(courses.Removed);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_CourseHasOrder_ThrowsDomainExceptionAndKeepsCourseAsync()
    {
        // Arrange
        var courses = new FakeCourseRepository(_course);
        var handler = CreateHandler(RoleNames.Admin, courses, orders: new FakeOrderReader(_course.CourseId));

        // Act
        async Task Act() => await handler.Handle(new DeleteCourseCommand(_course.CourseId), CancellationToken.None);

        // Assert
        var exception = await Assert.ThrowsAsync<DomainException>(Act);
        Assert.Equal("COURSE_HAS_ORDER", exception.ErrorCode);
        Assert.Empty(courses.Removed);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }
}

internal sealed class FakeOrderReader(params Guid[] coursesWithOrder) : IOrderReader
{
    public Task<bool> HasAnyForCourseAsync(Guid courseId, CancellationToken cancellationToken) =>
        Task.FromResult(coursesWithOrder.Contains(courseId));

    /// <summary>Đơn kèm Học viên sở hữu, dùng cho test truy vấn Đơn/Thanh toán.</summary>
    public List<(Guid StudentId, TeduMarket.Application.Order.OrderDto Order)> Owned { get; } = [];

    public Task<TeduMarket.Application.Order.OrderDto?> FindOwnedAsync(Guid orderId, Guid studentId, CancellationToken cancellationToken) =>
        Task.FromResult(Owned.Where(entry => entry.StudentId == studentId && entry.Order.OrderId == orderId).Select(entry => entry.Order).FirstOrDefault());

    public List<(Guid StudentId, int PageNumber, int PageSize)> OwnedListCalls { get; } = [];

    public List<(string? Status, int PageNumber, int PageSize)> ManagedListCalls { get; } = [];

    public Task<TeduMarket.Application.Common.Paging.PagedResult<TeduMarket.Application.Order.Queries.ListOrderHistory.OrderHistoryDto>> ListOwnedAsync(
        Guid studentId, int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        OwnedListCalls.Add((studentId, pageNumber, pageSize));
        return Task.FromResult(new TeduMarket.Application.Common.Paging.PagedResult<TeduMarket.Application.Order.Queries.ListOrderHistory.OrderHistoryDto>([], pageNumber, pageSize, 0));
    }

    public Task<TeduMarket.Application.Common.Paging.PagedResult<TeduMarket.Application.Order.Queries.ListManagedOrders.ManagedOrderDto>> ListManagedAsync(
        string? status, int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        ManagedListCalls.Add((status, pageNumber, pageSize));
        return Task.FromResult(new TeduMarket.Application.Common.Paging.PagedResult<TeduMarket.Application.Order.Queries.ListManagedOrders.ManagedOrderDto>([], pageNumber, pageSize, 0));
    }
}
