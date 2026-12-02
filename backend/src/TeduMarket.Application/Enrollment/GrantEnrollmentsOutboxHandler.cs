using System.Globalization;
using System.Text.Json;
using TeduMarket.Application.Common.Outbox;
using TeduMarket.Application.Notification;
using TeduMarket.Application.Order;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Enrollment;
using TeduMarket.Domain.Order;
using TeduMarket.Domain.Outbox;

namespace TeduMarket.Application.Enrollment;

/// <summary>
/// Xử lý <see cref="OrderPaidPayload"/> (FR-14): tạo Enrollment cho từng khóa trong Đơn đúng 1 lần rồi gửi email hoàn thành Đơn.
/// Idempotent: khóa đã có Enrollment thì bỏ qua (unique <c>(student_id, course_id)</c> chặn trùng khi hai lần xử lý chồng nhau),
/// khóa chống gửi trùng của email là id message. Enrollment được lưu trước khi gửi email, nên email lỗi chỉ làm job thử lại
/// mà không chặn quyền học.
/// </summary>
public sealed class GrantEnrollmentsOutboxHandler(
    IEnrollmentReader enrollmentReader,
    IEnrollmentRepository enrollmentRepository,
    IUnitOfWork unitOfWork,
    IOrderCompletionReader orderReader,
    IEmailSender emailSender,
    IStudentWebLinks links,
    TimeProvider clock) : IOutboxMessageHandler
{
    private static readonly CultureInfo _vietnamese = CultureInfo.GetCultureInfo("vi-VN");

    public string MessageType => OrderPaidPayload.MessageType;

    public async Task HandleAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Deserialize<OrderPaidPayload>(message.Payload)
            ?? throw new InvalidOperationException($"Nội dung message {message.OutboxMessageId} không hợp lệ");

        var order = await orderReader.FindAsync(payload.OrderId, cancellationToken)
            ?? throw new InvalidOperationException($"Không có dữ liệu email cho Đơn {payload.OrderId}");
        if (order.Status != nameof(OrderStatus.Paid))
        {
            // Admin đã chuyển Đơn khỏi Đã thanh toán (T51) trước khi job chạy: không tạo Enrollment, không gửi email.
            return;
        }

        await GrantAsync(payload, cancellationToken);
        await emailSender.SendAsync(BuildEmail(order, links.MyCoursesUrl), message.OutboxMessageId.ToString(), cancellationToken);
    }

    private async Task GrantAsync(OrderPaidPayload payload, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        foreach (var courseId in payload.CourseIds.Distinct())
        {
            if (await enrollmentReader.ExistsAsync(payload.StudentId, courseId, cancellationToken))
            {
                continue;
            }

            enrollmentRepository.Add(Domain.Enrollment.Enrollment.Create(payload.StudentId, courseId, now));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static EmailMessage BuildEmail(OrderCompletionDto order, Uri myCoursesUrl)
    {
        var subject = $"Đơn {order.OrderCode} đã hoàn thành";
        var total = order.FinalPrice.ToString("N0", _vietnamese) + " đồng";
        var htmlCourses = string.Concat(order.CourseTitles.Select(title => $"<li>{Encode(title)}</li>"));
        var textCourses = string.Join(Environment.NewLine, order.CourseTitles.Select(title => $"- {title}"));
        var html = $"""
            <p>Chào bạn,</p>
            <p>Đơn <strong>{Encode(order.OrderCode)}</strong> đã được thanh toán. Bạn có quyền học các khóa sau:</p>
            <ul>{htmlCourses}</ul>
            <p>Tổng tiền: <strong>{Encode(total)}</strong></p>
            <p><a href="{Encode(myCoursesUrl.AbsoluteUri)}">Vào Khóa học của tôi</a></p>
            """;
        var text = $"""
            Chào bạn,

            Đơn {order.OrderCode} đã được thanh toán. Bạn có quyền học các khóa sau:
            {textCourses}

            Tổng tiền: {total}

            Vào Khóa học của tôi: {myCoursesUrl.AbsoluteUri}
            """;
        return new EmailMessage(order.StudentEmail, subject, html, text);
    }

    // WebUtility.HtmlEncode đổi cả chữ có dấu (ó → &#243;); chỉ cần thoát các ký tự đặc biệt của HTML.
    private static string Encode(string value) => value
        .Replace("&", "&amp;", StringComparison.Ordinal)
        .Replace("<", "&lt;", StringComparison.Ordinal)
        .Replace(">", "&gt;", StringComparison.Ordinal)
        .Replace("\"", "&quot;", StringComparison.Ordinal)
        .Replace("'", "&#39;", StringComparison.Ordinal);
}
