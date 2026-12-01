using Microsoft.Extensions.Time.Testing;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Coupon;
using TeduMarket.Application.Coupon.Commands.CreateCoupon;
using TeduMarket.Application.Coupon.Commands.DeleteCoupon;
using TeduMarket.Application.Coupon.Commands.UpdateCoupon;
using TeduMarket.Application.Coupon.Queries.ListCoupons;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Tests.Coupon;

[Trait("Category", "Unit")]
public sealed class CouponCommandHandlerTests
{
    private readonly FakeCouponUnitOfWork _unitOfWork = new();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));

    private DateTimeOffset Future => _clock.GetUtcNow().AddDays(3);

    private CreateCouponCommandHandler CreateHandler(string role, FakeCouponRepository repository, FakeCouponCourseReader? courseReader = null) =>
        new(new FakeCouponCurrentUser(role), repository, new FakeCouponReader(), courseReader ?? new FakeCouponCourseReader(), _unitOfWork, _clock);

    private UpdateCouponCommandHandler UpdateHandler(string role, FakeCouponRepository repository, FakeCouponCourseReader? courseReader = null) =>
        new(new FakeCouponCurrentUser(role), repository, new FakeCouponReader(), courseReader ?? new FakeCouponCourseReader(), _unitOfWork, _clock);

    private Domain.Coupon.Coupon ExistingCoupon() =>
        Domain.Coupon.Coupon.Create("OLD", 10, Future, true, null, _clock.GetUtcNow());

    [Fact]
    public async Task Handle_CreateAsAdmin_AddsNormalizedCouponAndSavesOnceAsync()
    {
        // Arrange
        var repository = new FakeCouponRepository();
        var courseId = Guid.NewGuid();

        // Act
        var result = await CreateHandler(RoleNames.Admin, repository)
            .Handle(new CreateCouponCommand(" sale20 ", 20, Future, false, [courseId]), CancellationToken.None);

        // Assert
        var added = Assert.Single(repository.Added);
        Assert.Equal("SALE20", added.Code);
        Assert.Equal(20, added.DiscountPercent);
        Assert.Equal([courseId], added.Courses.Select(course => course.CourseId));
        Assert.Equal(added.CouponId, result.CouponId);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData(RoleNames.Instructor)]
    [InlineData(RoleNames.Student)]
    public async Task Handle_CreateNotAdmin_ThrowsForbiddenWithoutChangesAsync(string role)
    {
        // Arrange
        var repository = new FakeCouponRepository();

        // Act
        var act = async () => await CreateHandler(role, repository)
            .Handle(new CreateCouponCommand("SALE", 10, Future, true, null), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(act);
        Assert.Empty(repository.Added);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-60)]
    public async Task Handle_CreateExpiresNotInFuture_ThrowsFieldErrorOnExpiresAtAsync(int secondsFromNow)
    {
        // Arrange
        var repository = new FakeCouponRepository();

        // Act
        var act = async () => await CreateHandler(RoleNames.Admin, repository).Handle(
            new CreateCouponCommand("SALE", 10, _clock.GetUtcNow().AddSeconds(secondsFromNow), true, null), CancellationToken.None);

        // Assert
        var exception = await Assert.ThrowsAsync<RequestValidationException>(act);
        Assert.True(exception.Errors.ContainsKey("expiresAt"));
        Assert.Empty(repository.Added);
    }

    [Fact]
    public async Task Handle_CreateCodeTaken_ThrowsFieldErrorOnCodeAsync()
    {
        // Arrange
        var repository = new FakeCouponRepository(codeTaken: true);

        // Act
        var act = async () => await CreateHandler(RoleNames.Admin, repository)
            .Handle(new CreateCouponCommand("sale", 10, Future, true, null), CancellationToken.None);

        // Assert
        var exception = await Assert.ThrowsAsync<RequestValidationException>(act);
        Assert.True(exception.Errors.ContainsKey("code"));
        Assert.Equal("SALE", repository.CodeSeen);
        Assert.Empty(repository.Added);
    }

    [Fact]
    public async Task Handle_CreateUnknownCourse_ThrowsFieldErrorOnCourseIdsAsync()
    {
        // Arrange
        var repository = new FakeCouponRepository();
        var missingId = Guid.NewGuid();

        // Act
        var act = async () => await CreateHandler(RoleNames.Admin, repository, new FakeCouponCourseReader(missingId))
            .Handle(new CreateCouponCommand("SALE", 10, Future, false, [missingId]), CancellationToken.None);

        // Assert
        var exception = await Assert.ThrowsAsync<RequestValidationException>(act);
        Assert.True(exception.Errors.ContainsKey("courseIds"));
        Assert.Empty(repository.Added);
    }

    [Fact]
    public async Task Handle_CreateAllCoursesWithUnknownIds_IgnoresCourseListAsync()
    {
        // Arrange
        var repository = new FakeCouponRepository();
        var missingId = Guid.NewGuid();

        // Act
        await CreateHandler(RoleNames.Admin, repository, new FakeCouponCourseReader(missingId))
            .Handle(new CreateCouponCommand("SALE", 10, Future, true, [missingId]), CancellationToken.None);

        // Assert
        Assert.Empty(Assert.Single(repository.Added).Courses);
    }

    [Fact]
    public async Task Handle_UpdateAsAdmin_ChangesCouponAndSavesOnceAsync()
    {
        // Arrange
        var coupon = ExistingCoupon();
        var repository = new FakeCouponRepository(coupon);
        var pastExpiry = _clock.GetUtcNow().AddDays(-1);

        // Act
        await UpdateHandler(RoleNames.Admin, repository)
            .Handle(new UpdateCouponCommand(coupon.CouponId, "new", 40, pastExpiry, true, null), CancellationToken.None);

        // Assert
        Assert.Equal("NEW", coupon.Code);
        Assert.Equal(40, coupon.DiscountPercent);
        Assert.Equal(pastExpiry, coupon.ExpiresAt);
        Assert.Equal(_clock.GetUtcNow(), coupon.UpdatedAt);
        Assert.Equal(coupon.CouponId, repository.ExcludedIdSeen);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData(RoleNames.Instructor)]
    [InlineData(RoleNames.Student)]
    public async Task Handle_UpdateNotAdmin_ThrowsForbiddenAndKeepsCouponAsync(string role)
    {
        // Arrange
        var coupon = ExistingCoupon();

        // Act
        var act = async () => await UpdateHandler(role, new FakeCouponRepository(coupon))
            .Handle(new UpdateCouponCommand(coupon.CouponId, "NEW", 40, Future, true, null), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(act);
        Assert.Equal("OLD", coupon.Code);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_UpdateUnknownCoupon_ThrowsNotFoundAsync()
    {
        // Arrange
        var repository = new FakeCouponRepository();

        // Act
        var act = async () => await UpdateHandler(RoleNames.Admin, repository)
            .Handle(new UpdateCouponCommand(Guid.NewGuid(), "NEW", 40, Future, true, null), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_UpdateCodeTaken_ThrowsFieldErrorOnCodeAsync()
    {
        // Arrange
        var coupon = ExistingCoupon();

        // Act
        var act = async () => await UpdateHandler(RoleNames.Admin, new FakeCouponRepository(coupon, codeTaken: true))
            .Handle(new UpdateCouponCommand(coupon.CouponId, "TAKEN", 40, Future, true, null), CancellationToken.None);

        // Assert
        Assert.True((await Assert.ThrowsAsync<RequestValidationException>(act)).Errors.ContainsKey("code"));
        Assert.Equal("OLD", coupon.Code);
    }

    [Fact]
    public async Task Handle_UpdateUnknownCourse_ThrowsFieldErrorOnCourseIdsAsync()
    {
        // Arrange
        var coupon = ExistingCoupon();
        var missingId = Guid.NewGuid();

        // Act
        var act = async () => await UpdateHandler(RoleNames.Admin, new FakeCouponRepository(coupon), new FakeCouponCourseReader(missingId))
            .Handle(new UpdateCouponCommand(coupon.CouponId, "OLD", 40, Future, false, [missingId]), CancellationToken.None);

        // Assert
        Assert.True((await Assert.ThrowsAsync<RequestValidationException>(act)).Errors.ContainsKey("courseIds"));
    }

    [Fact]
    public async Task Handle_DeleteAsAdmin_RemovesCouponAndSavesOnceAsync()
    {
        // Arrange
        var coupon = ExistingCoupon();
        var repository = new FakeCouponRepository(coupon);
        var handler = new DeleteCouponCommandHandler(new FakeCouponCurrentUser(RoleNames.Admin), repository, _unitOfWork);

        // Act
        await handler.Handle(new DeleteCouponCommand(coupon.CouponId), CancellationToken.None);

        // Assert
        Assert.Equal([coupon], repository.Removed);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData(RoleNames.Instructor)]
    [InlineData(RoleNames.Student)]
    public async Task Handle_DeleteNotAdmin_ThrowsForbiddenWithoutChangesAsync(string role)
    {
        // Arrange
        var coupon = ExistingCoupon();
        var repository = new FakeCouponRepository(coupon);
        var handler = new DeleteCouponCommandHandler(new FakeCouponCurrentUser(role), repository, _unitOfWork);

        // Act
        var act = async () => await handler.Handle(new DeleteCouponCommand(coupon.CouponId), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(act);
        Assert.Empty(repository.Removed);
    }

    [Fact]
    public async Task Handle_DeleteUnknownCoupon_ThrowsNotFoundAsync()
    {
        // Arrange
        var handler = new DeleteCouponCommandHandler(new FakeCouponCurrentUser(RoleNames.Admin), new FakeCouponRepository(), _unitOfWork);

        // Act
        var act = async () => await handler.Handle(new DeleteCouponCommand(Guid.NewGuid()), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);
    }

    [Fact]
    public async Task Handle_ListAsAdmin_ReturnsReaderResultAsync()
    {
        // Arrange
        var coupons = new[] { new CouponDto(Guid.NewGuid(), "SALE", 10, _clock.GetUtcNow(), true, []) };
        var handler = new ListCouponsQueryHandler(new FakeCouponCurrentUser(RoleNames.Admin), new FakeCouponReader(coupons));

        // Act
        var result = await handler.Handle(new ListCouponsQuery(), CancellationToken.None);

        // Assert
        Assert.Equal(coupons, result);
    }

    [Theory]
    [InlineData(RoleNames.Instructor)]
    [InlineData(RoleNames.Student)]
    public async Task Handle_ListNotAdmin_ThrowsForbiddenAsync(string role)
    {
        // Arrange
        var handler = new ListCouponsQueryHandler(new FakeCouponCurrentUser(role), new FakeCouponReader());

        // Act
        var act = async () => await handler.Handle(new ListCouponsQuery(), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(act);
    }
}
