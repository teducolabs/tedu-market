using Mediator;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Enrollment;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Cart;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Coupon;

namespace TeduMarket.Application.Cart.Commands.AddCourseToCart;

public sealed class AddCourseToCartCommandHandler(
    ICurrentUser currentUser,
    ICartRepository cartRepository,
    ICartReader cartReader,
    IEnrollmentReader enrollmentReader,
    ICouponRepository couponRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : ICommandHandler<AddCourseToCartCommand, CartDto>
{
    public async ValueTask<CartDto> Handle(AddCourseToCartCommand command, CancellationToken cancellationToken)
    {
        var studentId = CartAccess.RequireStudentId(currentUser, "thêm khóa vào Giỏ hàng");
        if (await enrollmentReader.ExistsAsync(studentId, command.CourseId, cancellationToken))
        {
            throw new DomainException("COURSE_ALREADY_OWNED", "Bạn đã sở hữu khóa này");
        }

        if (!await cartReader.IsPublishedAsync(command.CourseId, cancellationToken))
        {
            throw new NotFoundException("Không tìm thấy Khóa học");
        }

        var now = timeProvider.GetUtcNow();
        var cart = await cartRepository.FindByStudentAsync(studentId, cancellationToken);
        if (cart is null)
        {
            cart = Domain.Cart.Cart.Create(studentId, now);
            cartRepository.Add(cart);
        }

        cart.AddCourse(command.CourseId, now);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await CartViewBuilder.BuildAsync(studentId, cart, cartReader, couponRepository, now, cancellationToken);
    }
}
