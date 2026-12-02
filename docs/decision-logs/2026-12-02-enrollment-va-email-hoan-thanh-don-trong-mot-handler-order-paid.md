---
date: 2026-12-02
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-14, NFR-02, NFR-04, NFR-05, 2026-11-11-job-nen-hosted-service-voi-outbox-thay-hangfire.md, 2026-11-26-gui-email-resend-qua-http-o-t18.md]
cards: [T50]
---
# Enrollment và email hoàn thành Đơn xử lý trong một handler của message order.paid

## Bối cảnh
T50 phải tạo Enrollment từ `OutboxMessage` `order.paid` và gửi email hoàn thành Đơn. `OutboxProcessor` chỉ cho mỗi loại message đúng một handler (`SingleOrDefault`), và giao message at-least-once. Architecture ghi email tách khỏi Enrollment để lỗi email không chặn quyền học.

## Các lựa chọn đã xem xét
- Hai handler cho cùng loại message: processor không hỗ trợ, phải đổi hạ tầng Outbox dùng chung.
- Handler Enrollment ghi thêm một OutboxMessage `notification.order-completed-email` trong cùng transaction: tách sạch nhưng nếu process chết sau `SaveChanges` và trước khi đặt `processed_at` thì lần giao lại ghi message email thứ hai có id khác, `Idempotency-Key` khác nên Học viên nhận hai email.
- Một handler: lưu Enrollment (một `SaveChanges`) rồi gửi email với `Idempotency-Key` = `OutboxMessageId` của message `order.paid`: được chọn.
- Enrollment dùng `INSERT ... ON CONFLICT DO NOTHING` bằng SQL thô: không chọn, đi vòng qua repository/unit of work; kiểm tra `ExistsAsync` trước + unique index làm lưới an toàn là đủ vì `FOR UPDATE SKIP LOCKED` đã tránh hai instance lấy cùng message.

## Quyết định
`GrantEnrollmentsOutboxHandler` (Application) làm hai việc theo thứ tự: tạo Enrollment còn thiếu rồi gửi email. Email lỗi hoặc chưa cấu hình Resend thì ném exception, message ở lại `Pending` và thử lại theo backoff; lần thử lại không tạo Enrollment trùng và gửi email với cùng khóa chống trùng.

## Lý do
Giữ nguyên hạ tầng Outbox; Enrollment đã commit trước khi gọi Resend nên lỗi email không chặn quyền học (kiến trúc Notification) và Enrollment đạt NFR-02 ngay lần xử lý đầu; khóa chống trùng ổn định qua các lần giao lại (NFR-04). Tên khóa trong email lấy từ Bản đã duyệt gần nhất, cùng nguồn Khóa học của tôi.

## Đánh đổi / hệ quả
Email lỗi kéo dài làm message `order.paid` đủ 5 lần thử và chuyển `Failed` dù Enrollment đã đúng; cần theo dõi message `Failed` (chưa có màn hình). Hai nhiệm vụ cùng một handler nên nếu sau này cần gửi lại email riêng thì phải thêm loại message mới. Nội dung email do agent soạn tạm theo FR-14 ("do PO soạn" ở prd.md), cần PO xác nhận.

## Bằng chứng
Agent chọn tạm khi làm T50; chủ dự án chưa xác nhận. Test `GrantEnrollmentsOutboxHandlerTests`, `OrderPaidEnrollmentTests`.
