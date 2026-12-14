using Mediator;
using TeduMarket.Application.Cart;
using TeduMarket.Application.Enrollment;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Cart;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Coupon;
using TeduMarket.Domain.Order;

namespace TeduMarket.Application.Order.Commands.Checkout;

public sealed class CheckoutCommandHandler(
    ICurrentUser currentUser,
    IOrderRepository orderRepository,
    ICartRepository cartRepository,
    ICartReader cartReader,
    ICouponRepository couponRepository,
    IEnrollmentReader enrollmentReader,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : ICommandHandler<CheckoutCommand, OrderDto>
{
    public async ValueTask<OrderDto> Handle(CheckoutCommand command, CancellationToken cancellationToken)
    {
        var studentId = CartAccess.RequireStudentId(currentUser, "Checkout");
        var idempotencyKey = command.IdempotencyKey!;
        var replayed = await orderRepository.FindByIdempotencyKeyAsync(studentId, idempotencyKey, cancellationToken);
        if (replayed is not null)
        {
            return OrderMapper.ToDto(replayed);
        }

        try
        {
            return await CreateOrderAsync(studentId, idempotencyKey, cancellationToken);
        }
        catch (DomainException)
        {
            // Yêu cầu song song cùng idempotency key: yêu cầu thắng đã tạo Đơn và xóa giỏ nên yêu cầu thua thấy giỏ trống/khóa đang trong Đơn; trả lại Đơn đó thay vì báo lỗi.
            replayed = await orderRepository.FindByIdempotencyKeyAsync(studentId, idempotencyKey, cancellationToken);
            if (replayed is null)
            {
                throw;
            }

            return OrderMapper.ToDto(replayed);
        }
    }

    private async Task<OrderDto> CreateOrderAsync(Guid studentId, string idempotencyKey, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var cart = await cartRepository.FindByStudentAsync(studentId, cancellationToken);
        var view = await CartViewBuilder.BuildAsync(studentId, cart, cartReader, couponRepository, now, cancellationToken);
        if (cart is null || view.Items.Count == 0)
        {
            throw new DomainException("CART_EMPTY", "Giỏ hàng đang trống");
        }

        if (view.CouponIssue is { } issue)
        {
            throw new DomainException(issue.ErrorCode, issue.Message);
        }

        var courseIds = view.Items.Select(item => item.CourseId).ToList();
        foreach (var courseId in courseIds)
        {
            if (!await cartReader.IsPublishedAsync(courseId, cancellationToken))
            {
                throw new DomainException("COURSE_NOT_AVAILABLE", "Có khóa trong giỏ hiện không còn được bán");
            }

            if (await enrollmentReader.ExistsAsync(studentId, courseId, cancellationToken))
            {
                throw new DomainException("COURSE_ALREADY_OWNED", "Bạn đã sở hữu khóa này");
            }
        }

        if ((await orderRepository.FindCourseIdsInActiveOrdersAsync(studentId, courseIds, now, cancellationToken)).Count > 0)
        {
            throw new DomainException("COURSE_IN_ACTIVE_ORDER", "Có khóa trong giỏ đang nằm trong một Đơn chưa hoàn tất");
        }

        var order = Domain.Order.Order.Create(studentId, idempotencyKey, view.CouponCode, await PriceLinesAsync(view, now, cancellationToken), now);
        orderRepository.Add(order);
        cart.Clear(now);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return OrderMapper.ToDto(order);
    }

    // Giá cuối tính lại từ Giá và Coupon hiện tại, không tin giá đã hiển thị ở Giỏ hàng (architecture §3 Cart).
    private async Task<IReadOnlyCollection<OrderLine>> PriceLinesAsync(CartDto view, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var lines = CartViewBuilder.ToLines(view.Items);
        if (view.CouponCode is null)
        {
            return [.. lines.Select(line => new OrderLine(line.CourseId, line.Price, line.Price))];
        }

        var coupon = await couponRepository.FindByCodeAsync(view.CouponCode, cancellationToken)
            ?? throw new DomainException("COUPON_NOT_FOUND", "Không tìm thấy Coupon");
        return [.. coupon.CalculateLinePrices(lines, now).Select(line => new OrderLine(line.CourseId, line.Price, line.FinalPrice))];
    }
}
