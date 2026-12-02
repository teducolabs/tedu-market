using Mediator;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Identity;
using TeduMarket.Domain.Order;

namespace TeduMarket.Application.Order.Commands.ResolveOrder;

public sealed class ResolveOrderCommandHandler(
    ICurrentUser currentUser,
    IOrderRepository orderRepository,
    IOrderResolutionRecorder recorder,
    TimeProvider timeProvider)
    : ICommandHandler<ResolveOrderCommand, OrderResolutionDto>
{
    public async ValueTask<OrderResolutionDto> Handle(ResolveOrderCommand command, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } adminId || !currentUser.IsInRole(RoleNames.Admin))
        {
            throw new ForbiddenException("Chỉ Admin mới được xử lý Đơn");
        }

        var order = await orderRepository.FindByIdAsync(command.OrderId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy Đơn");
        var status = Enum.Parse<OrderStatus>(command.Status!);
        var now = timeProvider.GetUtcNow();
        var resolution = OrderResolution.Create(order.OrderId, adminId, order.Status, status, now);

        var paidMessage = status == OrderStatus.Paid
            ? OrderPaidPayload.CreateOutboxMessage(order.OrderId, order.StudentId, [.. order.Items.Select(item => item.CourseId)], now)
            : null;
        if (!await recorder.TryRecordAsync(order, resolution, paidMessage, cancellationToken))
        {
            throw new DomainException("ORDER_STATUS_CHANGED", "Đơn vừa được cập nhật, vui lòng xem lại");
        }

        return new OrderResolutionDto(
            order.OrderId, order.OrderCode, order.Status.ToString(), status.ToString(), adminId, now);
    }
}
