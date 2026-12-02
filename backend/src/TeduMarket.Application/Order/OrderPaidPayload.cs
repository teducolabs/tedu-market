using System.Text.Json;
using TeduMarket.Domain.Outbox;

namespace TeduMarket.Application.Order;

/// <summary>Nội dung JSON của <see cref="OutboxMessage"/> loại <see cref="MessageType"/>: Đơn vừa Đã thanh toán, để tạo Enrollment (T50).</summary>
public sealed record OrderPaidPayload(Guid OrderId, Guid StudentId, IReadOnlyCollection<Guid> CourseIds)
{
    public const string MessageType = "order.paid";

    /// <summary>Tạo message; người gọi ghi nó cùng transaction với việc chuyển Đơn sang Đã thanh toán.</summary>
    public static OutboxMessage CreateOutboxMessage(Guid orderId, Guid studentId, IReadOnlyCollection<Guid> courseIds, DateTimeOffset createdAt) =>
        OutboxMessage.Create(MessageType, JsonSerializer.Serialize(new OrderPaidPayload(orderId, studentId, courseIds)), createdAt);
}
