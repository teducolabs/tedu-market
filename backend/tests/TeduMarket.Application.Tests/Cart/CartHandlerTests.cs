using Microsoft.Extensions.Time.Testing;
using TeduMarket.Application.Cart.Commands.AddCourseToCart;
using TeduMarket.Application.Cart.Commands.ApplyCartCoupon;
using TeduMarket.Application.Cart.Commands.RemoveCartCoupon;
using TeduMarket.Application.Cart.Commands.RemoveCourseFromCart;
using TeduMarket.Application.Cart.Queries.GetCart;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Identity;
using CartAggregate = TeduMarket.Domain.Cart.Cart;
using CouponAggregate = TeduMarket.Domain.Coupon.Coupon;

namespace TeduMarket.Application.Tests.Cart;

[Trait("Category", "Unit")]
public sealed class CartHandlerTests
{
    private readonly FakeCartUnitOfWork _unitOfWork = new();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));
    private readonly Guid _courseA = Guid.NewGuid();
    private readonly Guid _courseB = Guid.NewGuid();
    private readonly Guid _studentId = Guid.NewGuid();

    private Dictionary<Guid, decimal> Prices => new() { [_courseA] = 100_000m, [_courseB] = 200_000m };

    private CartAggregate CartWith(params Guid[] courseIds)
    {
        var cart = CartAggregate.Create(_studentId, _clock.GetUtcNow());
        foreach (var courseId in courseIds)
        {
            cart.AddCourse(courseId, _clock.GetUtcNow());
        }

        return cart;
    }

    private CouponAggregate Coupon(string code = "SALE", int percent = 10, bool all = true, DateTimeOffset? expiresAt = null, params Guid[] courseIds) =>
        CouponAggregate.Create(code, percent, expiresAt ?? _clock.GetUtcNow().AddDays(1), all, courseIds, _clock.GetUtcNow());

    private AddCourseToCartCommandHandler AddHandler(
        FakeCartRepository repository, string? role = RoleNames.Student, FakeCartEnrollmentReader? enrollments = null, Guid[]? published = null) =>
        new(new FakeCartUser(role, _studentId), repository, new FakeCartReader(repository, Prices, published ?? [_courseA, _courseB]),
            enrollments ?? new FakeCartEnrollmentReader(), new FakeCartCouponRepository(), _unitOfWork, _clock);

    [Fact]
    public async Task Handle_AddPublishedCourseWithoutCart_CreatesCartForStudentAndReturnsPricedViewAsync()
    {
        // Arrange
        var repository = new FakeCartRepository();

        // Act
        var cart = await AddHandler(repository).Handle(new AddCourseToCartCommand(_courseA), CancellationToken.None);

        // Assert
        var added = Assert.Single(repository.Added);
        Assert.Equal(_studentId, added.StudentId);
        Assert.Equal([_courseA], added.Items.Select(item => item.CourseId));
        Assert.Equal(1, _unitOfWork.SaveCount);
        Assert.Equal(100_000m, cart.FinalPrice);
        Assert.Equal(100_000m, Assert.Single(cart.Items).Price);
    }

    [Fact]
    public async Task Handle_AddToExistingCart_ReusesCartAndAccumulatesPriceAsync()
    {
        // Arrange
        var repository = new FakeCartRepository(CartWith(_courseA));

        // Act
        var cart = await AddHandler(repository).Handle(new AddCourseToCartCommand(_courseB), CancellationToken.None);

        // Assert
        Assert.Empty(repository.Added);
        Assert.Equal(2, cart.Items.Count);
        Assert.Equal(300_000m, cart.FinalPrice);
    }

    [Fact]
    public async Task Handle_AddOwnedCourse_ThrowsCourseAlreadyOwnedWithoutSavingAsync()
    {
        // Arrange
        var repository = new FakeCartRepository();
        var handler = AddHandler(repository, enrollments: new FakeCartEnrollmentReader(_courseA));

        // Act
        async Task Act() => await handler.Handle(new AddCourseToCartCommand(_courseA), CancellationToken.None);

        // Assert
        Assert.Equal("COURSE_ALREADY_OWNED", (await Assert.ThrowsAsync<DomainException>(Act)).ErrorCode);
        Assert.Empty(repository.Added);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_AddCourseNotPublished_ThrowsNotFoundWithoutSavingAsync()
    {
        // Arrange
        var repository = new FakeCartRepository();
        var handler = AddHandler(repository, published: []);

        // Act
        async Task Act() => await handler.Handle(new AddCourseToCartCommand(_courseA), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(Act);
        Assert.Empty(repository.Added);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(RoleNames.Admin)]
    [InlineData(RoleNames.Instructor)]
    public async Task Handle_AddNotStudent_ThrowsForbiddenWithoutReadingAsync(string? role)
    {
        // Arrange
        var repository = new FakeCartRepository();
        var handler = AddHandler(repository, role);

        // Act
        async Task Act() => await handler.Handle(new AddCourseToCartCommand(_courseA), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(Act);
        Assert.Null(repository.StudentIdSeen);
    }

    [Fact]
    public async Task Handle_RemoveCourse_RecalculatesFinalPriceWithCouponAsync()
    {
        // Arrange
        var cart = CartWith(_courseA, _courseB);
        cart.ApplyCoupon("SALE", _clock.GetUtcNow());
        var repository = new FakeCartRepository(cart);
        var handler = new RemoveCourseFromCartCommandHandler(
            new FakeCartUser(RoleNames.Student, _studentId), repository, new FakeCartReader(repository, Prices),
            new FakeCartCouponRepository(Coupon()), _unitOfWork, _clock);

        // Act
        var view = await handler.Handle(new RemoveCourseFromCartCommand(_courseB), CancellationToken.None);

        // Assert
        Assert.Equal([_courseA], view.Items.Select(item => item.CourseId));
        Assert.Equal(100_000m, view.ListTotal);
        Assert.Equal(10_000m, view.DiscountAmount);
        Assert.Equal(90_000m, view.FinalPrice);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_RemoveCourseNotInCartOrNoCart_ChangesNothingAsync()
    {
        // Arrange
        var repository = new FakeCartRepository();
        var handler = new RemoveCourseFromCartCommandHandler(
            new FakeCartUser(RoleNames.Student, _studentId), repository, new FakeCartReader(repository, Prices),
            new FakeCartCouponRepository(), _unitOfWork, _clock);

        // Act
        var view = await handler.Handle(new RemoveCourseFromCartCommand(_courseA), CancellationToken.None);

        // Assert
        Assert.Empty(view.Items);
        Assert.Equal(0m, view.FinalPrice);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_RemoveCourseGuest_ThrowsForbiddenAsync()
    {
        // Arrange
        var repository = new FakeCartRepository();
        var handler = new RemoveCourseFromCartCommandHandler(
            new FakeCartUser(null), repository, new FakeCartReader(repository), new FakeCartCouponRepository(), _unitOfWork, _clock);

        // Act
        async Task Act() => await handler.Handle(new RemoveCourseFromCartCommand(_courseA), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(Act);
    }

    private ApplyCartCouponCommandHandler ApplyHandler(FakeCartRepository repository, CouponAggregate? coupon, string? role = RoleNames.Student) =>
        new(new FakeCartUser(role, _studentId), repository, new FakeCartReader(repository, Prices), new FakeCartCouponRepository(coupon), _unitOfWork, _clock);

    [Fact]
    public async Task Handle_ApplyValidCoupon_StoresNormalizedCodeAndReturnsDiscountedPriceAsync()
    {
        // Arrange
        var cart = CartWith(_courseA, _courseB);
        var repository = new FakeCartRepository(cart);

        // Act
        var view = await ApplyHandler(repository, Coupon("SALE", 20)).Handle(new ApplyCartCouponCommand(" sale "), CancellationToken.None);

        // Assert
        Assert.Equal("SALE", cart.CouponCode);
        Assert.Equal("SALE", view.CouponCode);
        Assert.Equal(300_000m, view.ListTotal);
        Assert.Equal(60_000m, view.DiscountAmount);
        Assert.Equal(240_000m, view.FinalPrice);
        Assert.Null(view.CouponIssue);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_ApplyUnknownCoupon_ThrowsCouponNotFoundAsync()
    {
        // Arrange
        var repository = new FakeCartRepository(CartWith(_courseA));

        // Act
        async Task Act() => await ApplyHandler(repository, null).Handle(new ApplyCartCouponCommand("NOPE"), CancellationToken.None);

        // Assert
        Assert.Equal("COUPON_NOT_FOUND", (await Assert.ThrowsAsync<DomainException>(Act)).ErrorCode);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_ApplyExpiredCoupon_ThrowsCouponExpiredAndKeepsCartAsync()
    {
        // Arrange
        var cart = CartWith(_courseA);
        var repository = new FakeCartRepository(cart);
        var expired = Coupon(expiresAt: _clock.GetUtcNow().AddMinutes(-1));

        // Act
        async Task Act() => await ApplyHandler(repository, expired).Handle(new ApplyCartCouponCommand("SALE"), CancellationToken.None);

        // Assert
        var exception = await Assert.ThrowsAsync<DomainException>(Act);
        Assert.Equal("COUPON_EXPIRED", exception.ErrorCode);
        Assert.Equal("Coupon đã hết hạn", exception.Message);
        Assert.Null(cart.CouponCode);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_ApplyCouponForOtherCourse_ThrowsCouponNotApplicableAsync()
    {
        // Arrange
        var cart = CartWith(_courseA);
        var repository = new FakeCartRepository(cart);
        var coupon = Coupon(all: false, courseIds: _courseB);

        // Act
        async Task Act() => await ApplyHandler(repository, coupon).Handle(new ApplyCartCouponCommand("SALE"), CancellationToken.None);

        // Assert
        Assert.Equal("COUPON_NOT_APPLICABLE", (await Assert.ThrowsAsync<DomainException>(Act)).ErrorCode);
        Assert.Null(cart.CouponCode);
    }

    [Fact]
    public async Task Handle_ApplyCouponWithoutCart_ThrowsCouponNotApplicableAsync()
    {
        // Arrange
        var repository = new FakeCartRepository();

        // Act
        async Task Act() => await ApplyHandler(repository, Coupon()).Handle(new ApplyCartCouponCommand("SALE"), CancellationToken.None);

        // Assert
        Assert.Equal("COUPON_NOT_APPLICABLE", (await Assert.ThrowsAsync<DomainException>(Act)).ErrorCode);
    }

    [Fact]
    public async Task Handle_ApplyCouponNotStudent_ThrowsForbiddenAsync()
    {
        // Arrange
        var repository = new FakeCartRepository(CartWith(_courseA));

        // Act
        async Task Act() => await ApplyHandler(repository, Coupon(), RoleNames.Admin).Handle(new ApplyCartCouponCommand("SALE"), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(Act);
    }

    private RemoveCartCouponCommandHandler RemoveCouponHandler(FakeCartRepository repository, string? role = RoleNames.Student) =>
        new(new FakeCartUser(role, _studentId), repository, new FakeCartReader(repository, Prices), new FakeCartCouponRepository(Coupon()), _unitOfWork, _clock);

    [Fact]
    public async Task Handle_RemoveCouponApplied_ClearsCodeAndRestoresListPriceAsync()
    {
        // Arrange
        var cart = CartWith(_courseA);
        cart.ApplyCoupon("SALE", _clock.GetUtcNow());
        var repository = new FakeCartRepository(cart);

        // Act
        var view = await RemoveCouponHandler(repository).Handle(new RemoveCartCouponCommand(), CancellationToken.None);

        // Assert
        Assert.Null(cart.CouponCode);
        Assert.Null(view.CouponCode);
        Assert.Equal(100_000m, view.FinalPrice);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_RemoveCouponNoneApplied_SavesNothingAsync()
    {
        // Arrange
        var repository = new FakeCartRepository(CartWith(_courseA));

        // Act
        var view = await RemoveCouponHandler(repository).Handle(new RemoveCartCouponCommand(), CancellationToken.None);

        // Assert
        Assert.Equal(0, _unitOfWork.SaveCount);
        Assert.Equal(100_000m, view.FinalPrice);
    }

    [Fact]
    public async Task Handle_RemoveCouponGuest_ThrowsForbiddenAsync()
    {
        // Arrange
        var repository = new FakeCartRepository();

        // Act
        async Task Act() => await RemoveCouponHandler(repository, null).Handle(new RemoveCartCouponCommand(), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(Act);
    }

    private GetCartQueryHandler GetHandler(FakeCartRepository repository, CouponAggregate? coupon = null, string? role = RoleNames.Student) =>
        new(new FakeCartUser(role, _studentId), repository, new FakeCartReader(repository, Prices), new FakeCartCouponRepository(coupon), _clock);

    [Fact]
    public async Task Handle_GetCartWithoutCart_ReturnsEmptyViewAsync()
    {
        // Arrange
        var repository = new FakeCartRepository();

        // Act
        var view = await GetHandler(repository).Handle(new GetCartQuery(), CancellationToken.None);

        // Assert
        Assert.Empty(view.Items);
        Assert.Equal(0m, view.FinalPrice);
        Assert.Null(view.CouponCode);
        Assert.Equal(_studentId, repository.StudentIdSeen);
    }

    [Fact]
    public async Task Handle_GetCartWithValidCoupon_ReturnsDiscountedViewAsync()
    {
        // Arrange
        var cart = CartWith(_courseA);
        cart.ApplyCoupon("SALE", _clock.GetUtcNow());

        // Act
        var view = await GetHandler(new FakeCartRepository(cart), Coupon(percent: 50)).Handle(new GetCartQuery(), CancellationToken.None);

        // Assert
        Assert.Equal(50_000m, view.DiscountAmount);
        Assert.Equal(50_000m, view.FinalPrice);
        Assert.Null(view.CouponIssue);
    }

    [Fact]
    public async Task Handle_GetCartCouponNoLongerExists_ReturnsListPriceWithCouponNotFoundIssueAsync()
    {
        // Arrange
        var cart = CartWith(_courseA);
        cart.ApplyCoupon("SALE", _clock.GetUtcNow());

        // Act
        var view = await GetHandler(new FakeCartRepository(cart)).Handle(new GetCartQuery(), CancellationToken.None);

        // Assert
        Assert.Equal(100_000m, view.FinalPrice);
        Assert.Equal(0m, view.DiscountAmount);
        Assert.Equal("SALE", view.CouponCode);
        Assert.Equal("COUPON_NOT_FOUND", view.CouponIssue!.ErrorCode);
    }

    [Fact]
    public async Task Handle_GetCartCouponExpiredSinceApplied_ReturnsListPriceWithExpiredIssueAsync()
    {
        // Arrange
        var cart = CartWith(_courseA);
        cart.ApplyCoupon("SALE", _clock.GetUtcNow());
        var coupon = Coupon(expiresAt: _clock.GetUtcNow().AddHours(1));
        _clock.Advance(TimeSpan.FromHours(2));

        // Act
        var view = await GetHandler(new FakeCartRepository(cart), coupon).Handle(new GetCartQuery(), CancellationToken.None);

        // Assert
        Assert.Equal(100_000m, view.FinalPrice);
        Assert.Equal("COUPON_EXPIRED", view.CouponIssue!.ErrorCode);
        Assert.Equal("Coupon đã hết hạn", view.CouponIssue.Message);
    }

    [Fact]
    public async Task Handle_GetCartNotStudent_ThrowsForbiddenAsync()
    {
        // Arrange
        var repository = new FakeCartRepository();

        // Act
        async Task Act() => await GetHandler(repository, role: RoleNames.Admin).Handle(new GetCartQuery(), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(Act);
    }
}
