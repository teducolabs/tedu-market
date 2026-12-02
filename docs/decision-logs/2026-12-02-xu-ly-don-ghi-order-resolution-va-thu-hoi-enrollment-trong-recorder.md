---
date: 2026-12-02
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-14, FR-33, NFR-04, NFR-05, 2026-11-11-admin-chuyen-don-sang-hoan-thanh-hoac-huy.md, 2026-11-11-huy-don-thu-hoi-enrollment.md, 2026-12-02-enrollment-va-email-hoan-thanh-don-trong-mot-handler-order-paid.md]
cards: [T51]
---
# Xử lý đơn: bảng order_resolutions, UPDATE có điều kiện theo trạng thái đã thấy, thu hồi Enrollment cùng transaction

## Bối cảnh
FR-33 cho Admin chuyển Đơn ở bất kỳ trạng thái nào sang Đã thanh toán hoặc Đã hủy, lưu người thực hiện, và thu hồi Enrollment khi hủy Đơn đã có. Chưa chốt: lưu người thực hiện ở đâu, Đã thanh toán tạo Enrollment bằng đường nào, và xử lý đua với Hook, Admin khác, hay job Outbox đang chờ.

## Các lựa chọn đã xem xét
- Thêm cột `resolved_by`/`resolved_at` vào `orders`: chỉ giữ lần xử lý cuối, mất lịch sử mà UX mô tả ("lịch sử trạng thái").
- Bảng `order_resolutions` (mỗi lần Admin xử lý 1 dòng: Đơn, Admin, trạng thái trước, trạng thái sau, thời điểm): được chọn.
- Đã thanh toán tạo Enrollment trực tiếp trong handler: không chọn, trùng logic T50 và bỏ qua email hoàn thành Đơn.
- Đã thanh toán ghi `OutboxMessage` `order.paid` cùng transaction, job T50 tạo Enrollment và gửi email: được chọn.
- Chặn Admin xử lý Đơn đã Đã thanh toán sang Đã thanh toán, hoặc Đã hủy sang Đã hủy bằng 400 `ORDER_STATUS_UNCHANGED`: được chọn (không tạo bản ghi vô nghĩa).

## Quyết định
`POST /api/v1/orders/{orderId}/resolution` (policy `Admin`, Handler kiểm lại role), body `{status: "Paid"|"Cancelled"}`. `IOrderResolutionRecorder` (Infrastructure) trong 1 transaction: `UPDATE orders SET status = <mới> WHERE order_id = … AND status = <trạng thái Handler vừa đọc>`; không đổi dòng nào (Hook hoặc Admin khác vừa đổi) → 400 `ORDER_STATUS_CHANGED`. Đã thanh toán: ghi `OutboxMessage` `order.paid` (không ghi `Payment` vì không có tiền về qua Hook). Đã hủy từ Đã thanh toán: xóa `Enrollment` của các khóa trong Đơn, trừ khóa còn nằm trong Đơn Đã thanh toán khác của cùng Học viên. Ghi `order_resolutions`. `GrantEnrollmentsOutboxHandler` bỏ qua message (không Enrollment, không email) khi Đơn không còn Đã thanh toán.

## Lý do
Giữ nguyên đường Outbox của T50 (NFR-04, NFR-05); UPDATE có điều kiện là kiểu dùng chung của Hook và job hết hạn nên không cần khóa mới; bảng riêng giữ được lịch sử và là chỗ để màn hình Admin hiện "lịch sử trạng thái".

## Đánh đổi / hệ quả
Còn một cửa sổ rất hẹp: job Outbox đã đọc Đơn là Đã thanh toán nhưng chưa lưu Enrollment thì Admin hủy xong, Enrollment vẫn được tạo (không có khóa chặn). Chưa có Khoản chia (T60) nên hủy Đơn chưa đảo Khoản chia; T60 phải xử lý khi thêm. Hoàn tiền nằm ngoài hệ thống ([log](2026-11-11-huy-don-thu-hoi-enrollment.md)).

## Bằng chứng
Agent chọn tạm khi làm T51; chủ dự án chưa xác nhận. Test `OrderResolutionTests`, `ResolveOrderCommandHandlerTests`, `OrderResolutionTests` (domain).
