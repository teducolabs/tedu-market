---
date: 2026-12-02
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-08, FR-09, FR-30, NFR-10, Order, Cart]
cards: [T45]
---
# Checkout: khóa idempotency ở header, thua cuộc song song trả 409, giỏ làm trống cùng transaction

## Bối cảnh
T45 cần Checkout idempotent (FR-09), chặn khóa đã mua hoặc đang trong Đơn còn hiệu lực (FR-30) và rate limit (NFR-10). Tài liệu chưa nói khóa idempotency truyền thế nào, trùng khóa song song xử lý ra sao, giỏ làm gì sau Checkout, và Coupon hết hạn giữa chừng thì sao.

## Các lựa chọn đã xem xét
- Khóa idempotency trong body: không chọn, `POST /orders` không cần body; header `Idempotency-Key` là thông lệ (Resend cũng dùng ở T18).
- Trùng khóa song song: bắt `DbUpdateException` trong Handler (vi phạm quy tắc "catch chỉ ở 3 chỗ") hoặc advisory lock (cần transaction tường minh, thêm phức tạp) — không chọn. Chọn: unique index `(student_id, idempotency_key)` chặn ở DB, `GlobalExceptionHandler` đổi vi phạm unique và xung đột đồng thời thành 409 `CONFLICT` theo conventions §4; gọi lại cùng khóa nhận Đơn đã tạo.
- Giữ giỏ sau Checkout (xóa khi `Paid`): không chọn; FR-08 nói giỏ "không còn dùng cho đơn đó" và khóa đã nằm trong Đơn sẽ bị `COURSE_IN_ACTIVE_ORDER` nếu Checkout lại. Chọn làm trống giỏ (khóa + Coupon) cùng transaction tạo Đơn.
- Coupon trong giỏ hết hạn/không còn áp được lúc Checkout: tính giá đầy đủ (không chọn, Học viên trả nhiều hơn giá đã thấy mà không biết) hoặc từ chối 400 với mã lỗi Coupon (chọn).
- Handler Order ghi Cart: 6.3 cấm chạm bảng/entity module khác ở phía ghi. Dùng `ICartRepository` và hành vi `Cart.Clear` của module Cart thay vì bảng; cần vì làm trống giỏ phải atomic với tạo Đơn.

## Quyết định
`POST /api/v1/orders` nhận `Idempotency-Key` ở header, trả lại Đơn cũ khi trùng khóa, 409 cho request thua cuộc song song, từ chối Coupon không áp được, và làm trống giỏ cùng transaction.

## Lý do
FR-08, FR-09, FR-30, NFR-10; unique index là cách chống trùng không phụ thuộc thứ tự xử lý (NFR-04 cùng tinh thần).

## Đánh đổi / hệ quả
- Request thua cuộc song song nhận 409 chứ không phải Đơn ngay; web phải gọi lại (cùng khóa) khi gặp 409.
- Hai Checkout song song khác khóa cùng giỏ: không cần ràng buộc thêm, lần xóa dòng giỏ thứ hai không còn dòng nào nên báo xung đột đồng thời → 409, rollback cả Đơn (kiểm bằng integration test).
- `order_items` FK RESTRICT tới `courses`: `DeleteCourse` chặn khóa đã có Đơn bằng 400 `COURSE_HAS_ORDER` (kể cả Đơn đã hủy, vì dòng Đơn là hồ sơ tài chính).
- Khóa trong giỏ không còn `Published` lúc Checkout bị từ chối 400 `COURSE_NOT_AVAILABLE` (khớp luật Thêm vào giỏ chỉ nhận khóa Đã đăng).

## Bằng chứng
Agent chọn tạm khi làm T45; chủ dự án chưa xác nhận. `backend/tests/TeduMarket.Api.IntegrationTests/Order/CheckoutTests.cs`.
