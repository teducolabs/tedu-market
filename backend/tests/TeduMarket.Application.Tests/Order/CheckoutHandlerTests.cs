using Microsoft.Extensions.Time.Testing;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Order.Commands.Checkout;
using TeduMarket.Application.Tests.Cart;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Identity;
using TeduMarket.Domain.Order;
using CartAggregate = TeduMarket.Domain.Cart.Cart;
using CouponAggregate = TeduMarket.Domain.Coupon.Coupon;
using OrderAggregate = TeduMarket.Domain.Order.Order;

namespace TeduMarket.Application.Tests.Order;

internal sealed class FakeOrderRepository(params OrderAggregate[] existing) : IOrderRepository
{
    public List<OrderAggregate> Added { get; } = [];

    public void Add(OrderAggregate order) => Added.Add(order);

    public Task<OrderAggregate?> FindByIdempotencyKeyAsync(Guid studentId, string idempotencyKey, CancellationToken cancellationToken) =>
        Task.FromResult(existing.Concat(Added).FirstOrDefault(order => order.StudentId == studentId && order.IdempotencyKey == idempotencyKey));

    public Task<OrderAggregate?> FindByIdAsync(Guid orderId, CancellationToken cancellationToken) =>
        Task.FromResult(existing.Concat(Added).FirstOrDefault(order => order.OrderId == orderId));

    public Task<OrderAggregate?> FindByOrderCodeAsync(string orderCode, CancellationToken cancellationToken) =>
        Task.FromResult(existing.Concat(Added).FirstOrDefault(order => order.OrderCode == orderCode));

    public Task<IReadOnlyCollection<Guid>> FindCourseIdsInActiveOrdersAsync(
        Guid studentId, IReadOnlyCollection<Guid> courseIds, DateTimeOffset now, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyCollection<Guid>>(
            [.. existing.Where(order => order.StudentId == studentId && order.IsActiveAt(now)).SelectMany(order => order.Items).Select(item => item.CourseId).Where(courseIds.Contains)]);
}

[Trait("Category", "Unit")]
public sealed class CheckoutHandlerTests
{
    private readonly FakeCartUnitOfWork _unitOfWork = new();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 2, 9, 0, 0, TimeSpan.Zero));
    private readonly Guid _courseA = Guid.NewGuid();
    private readonly Guid _courseB = Guid.NewGuid();
    private readonly Guid _studentId = Guid.NewGuid();

    private List<Guid> Published => _published ??= [_courseA, _courseB];

    private List<Guid>? _published;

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

    private CheckoutCommandHandler Handler(
        FakeOrderRepository orders,
        FakeCartRepository carts,
        string? role = RoleNames.Student,
        CouponAggregate? coupon = null,
        FakeCartEnrollmentReader? enrollments = null) =>
        new(new FakeCartUser(role, _studentId), orders, carts, new FakeCartReader(carts, Prices, [.. Published]), new FakeCartCouponRepository(coupon),
            enrollments ?? new FakeCartEnrollmentReader(), _unitOfWork, _clock);

    [Fact]
    public async Task Handle_CartWithCourses_CreatesNewOrderWithFinalPriceAndClearsCartAsync()
    {
        // Arrange
        var orders = new FakeOrderRepository();
        var carts = new FakeCartRepository(CartWith(_courseA, _courseB));

        // Act
        var order = await Handler(orders, carts).Handle(new CheckoutCommand("key-1"), CancellationToken.None);

        // Assert
        var added = Assert.Single(orders.Added);
        Assert.Equal(_studentId, added.StudentId);
        Assert.Equal("New", order.Status);
        Assert.Equal(300_000m, order.FinalPrice);
        Assert.Equal(_clock.GetUtcNow().AddMinutes(15), order.ExpiresAt);
        Assert.Equal(2, order.Items.Count);
        Assert.Empty(carts.Current!.Items);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_CouponApplied_KeepsPerCourseFinalPriceOnOrderItemsAsync()
    {
        // Arrange
        var coupon = CouponAggregate.Create("SALE", 10, _clock.GetUtcNow().AddDays(1), false, [_courseA], _clock.GetUtcNow());
        var cart = CartWith(_courseA, _courseB);
        cart.ApplyCoupon("sale", _clock.GetUtcNow());
        var carts = new FakeCartRepository(cart);

        // Act
        var order = await Handler(new FakeOrderRepository(), carts, coupon: coupon).Handle(new CheckoutCommand("key-1"), CancellationToken.None);

        // Assert
        Assert.Equal("SALE", order.CouponCode);
        Assert.Equal(300_000m, order.ListTotal);
        Assert.Equal(10_000m, order.DiscountAmount);
        Assert.Equal(290_000m, order.FinalPrice);
        Assert.Equal(90_000m, order.Items.Single(item => item.CourseId == _courseA).FinalPrice);
        Assert.Equal(200_000m, order.Items.Single(item => item.CourseId == _courseB).FinalPrice);
    }

    [Fact]
    public async Task Handle_SameIdempotencyKeyTwice_CreatesSingleOrderAsync()
    {
        // Arrange
        var orders = new FakeOrderRepository();
        var carts = new FakeCartRepository(CartWith(_courseA));
        var handler = Handler(orders, carts);
        var first = await handler.Handle(new CheckoutCommand("key-1"), CancellationToken.None);

        // Act
        var second = await handler.Handle(new CheckoutCommand("key-1"), CancellationToken.None);

        // Assert
        Assert.Single(orders.Added);
        Assert.Equal(first.OrderId, second.OrderId);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_CourseNoLongerPublished_ThrowsCourseNotAvailableAsync()
    {
        // Arrange
        var orders = new FakeOrderRepository();
        var carts = new FakeCartRepository(CartWith(_courseA, _courseB));
        Published.Remove(_courseB);

        // Act
        var act = async () => await Handler(orders, carts).Handle(new CheckoutCommand("key-1"), CancellationToken.None);

        // Assert
        Assert.Equal("COURSE_NOT_AVAILABLE", (await Assert.ThrowsAsync<DomainException>(act)).ErrorCode);
        Assert.Empty(orders.Added);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_EmptyCart_ThrowsCartEmptyAsync()
    {
        // Arrange
        var carts = new FakeCartRepository(CartWith());

        // Act
        var act = async () => await Handler(new FakeOrderRepository(), carts).Handle(new CheckoutCommand("key-1"), CancellationToken.None);

        // Assert
        Assert.Equal("CART_EMPTY", (await Assert.ThrowsAsync<DomainException>(act)).ErrorCode);
    }

    [Fact]
    public async Task Handle_NoCart_ThrowsCartEmptyAsync()
    {
        // Arrange
        var carts = new FakeCartRepository();

        // Act
        var act = async () => await Handler(new FakeOrderRepository(), carts).Handle(new CheckoutCommand("key-1"), CancellationToken.None);

        // Assert
        Assert.Equal("CART_EMPTY", (await Assert.ThrowsAsync<DomainException>(act)).ErrorCode);
    }

    [Fact]
    public async Task Handle_CourseAlreadyOwned_ThrowsAndLeavesCartAsync()
    {
        // Arrange
        var orders = new FakeOrderRepository();
        var carts = new FakeCartRepository(CartWith(_courseA, _courseB));

        // Act
        var act = async () => await Handler(orders, carts, enrollments: new FakeCartEnrollmentReader(_courseB))
            .Handle(new CheckoutCommand("key-1"), CancellationToken.None);

        // Assert
        Assert.Equal("COURSE_ALREADY_OWNED", (await Assert.ThrowsAsync<DomainException>(act)).ErrorCode);
        Assert.Empty(orders.Added);
        Assert.Equal(2, carts.Current!.Items.Count);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_CourseInActiveOrder_ThrowsCourseInActiveOrderAsync()
    {
        // Arrange
        var earlier = OrderAggregate.Create(_studentId, "old", null, [new OrderLine(_courseA, 100_000m, 100_000m)], _clock.GetUtcNow().AddMinutes(-5));
        var carts = new FakeCartRepository(CartWith(_courseA));

        // Act
        var act = async () => await Handler(new FakeOrderRepository(earlier), carts).Handle(new CheckoutCommand("key-1"), CancellationToken.None);

        // Assert
        Assert.Equal("COURSE_IN_ACTIVE_ORDER", (await Assert.ThrowsAsync<DomainException>(act)).ErrorCode);
    }

    [Fact]
    public async Task Handle_CourseInExpiredOrder_CreatesOrderAsync()
    {
        // Arrange
        var earlier = OrderAggregate.Create(_studentId, "old", null, [new OrderLine(_courseA, 100_000m, 100_000m)], _clock.GetUtcNow().AddMinutes(-20));
        var carts = new FakeCartRepository(CartWith(_courseA));

        // Act
        var order = await Handler(new FakeOrderRepository(earlier), carts).Handle(new CheckoutCommand("key-1"), CancellationToken.None);

        // Assert
        Assert.Equal(100_000m, order.FinalPrice);
    }

    [Fact]
    public async Task Handle_CouponExpired_ThrowsCouponErrorAndLeavesCartAsync()
    {
        // Arrange
        var coupon = CouponAggregate.Create("SALE", 10, _clock.GetUtcNow().AddMinutes(1), true, [], _clock.GetUtcNow());
        var cart = CartWith(_courseA);
        cart.ApplyCoupon("SALE", _clock.GetUtcNow());
        var carts = new FakeCartRepository(cart);
        _clock.Advance(TimeSpan.FromMinutes(2));

        // Act
        var act = async () => await Handler(new FakeOrderRepository(), carts, coupon: coupon).Handle(new CheckoutCommand("key-1"), CancellationToken.None);

        // Assert
        Assert.Equal("COUPON_EXPIRED", (await Assert.ThrowsAsync<DomainException>(act)).ErrorCode);
        Assert.Single(carts.Current!.Items);
    }

    [Fact]
    public async Task Handle_CouponDeleted_ThrowsCouponNotFoundAsync()
    {
        // Arrange
        var cart = CartWith(_courseA);
        cart.ApplyCoupon("GONE", _clock.GetUtcNow());
        var carts = new FakeCartRepository(cart);

        // Act
        var act = async () => await Handler(new FakeOrderRepository(), carts).Handle(new CheckoutCommand("key-1"), CancellationToken.None);

        // Assert
        Assert.Equal("COUPON_NOT_FOUND", (await Assert.ThrowsAsync<DomainException>(act)).ErrorCode);
    }

    [Theory]
    [InlineData(RoleNames.Admin)]
    [InlineData(null)]
    public async Task Handle_NotStudent_ThrowsForbiddenAsync(string? role)
    {
        // Arrange
        var carts = new FakeCartRepository(CartWith(_courseA));

        // Act
        var act = async () => await Handler(new FakeOrderRepository(), carts, role).Handle(new CheckoutCommand("key-1"), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(act);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Validate_MissingIdempotencyKey_ReportsIdempotencyKeyError(string? key)
    {
        // Arrange
        var validator = new CheckoutCommandValidator();

        // Act
        var result = validator.Validate(new CheckoutCommand(key));

        // Assert
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CheckoutCommand.IdempotencyKey));
    }

    [Fact]
    public void Validate_TooLongIdempotencyKey_ReportsIdempotencyKeyError()
    {
        // Arrange
        var validator = new CheckoutCommandValidator();

        // Act
        var result = validator.Validate(new CheckoutCommand(new string('k', OrderAggregate.IdempotencyKeyMaxLength + 1)));

        // Assert
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CheckoutCommand.IdempotencyKey));
    }

    [Fact]
    public void Validate_ValidIdempotencyKey_Passes()
    {
        // Arrange
        var validator = new CheckoutCommandValidator();

        // Act
        var result = validator.Validate(new CheckoutCommand("key-1"));

        // Assert
        Assert.True(result.IsValid);
    }
}
